using System.Globalization;
using System.Text.Json;

namespace AutoLog.Services;

public class NearbyStation
{
    public string Brand { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double DistanceKm { get; set; }
    public double PricePerLiter { get; set; }
    public double TripFuelCost { get; set; }
    public double TotalEffectiveCost { get; set; }
    public double SavingsVsNearest { get; set; }
    public bool IsBestChoice { get; set; }

    public string DistanceDisplay => $"{DistanceKm:F1} км";
    public string PriceDisplay => $"{PricePerLiter:F2} грн/л";
    public string TotalCostDisplay => $"{TotalEffectiveCost:F0} грн";
    public string TripCostDisplay => $"Дорога туди-назад: +{TripFuelCost:F1} грн";
    public string BadgeText => IsBestChoice ? "★ НАЙВИГІДНІШИЙ ВАРІАНТ" : "";
    public string BorderColor => IsBestChoice ? "#10B981" : "#3B4764";
}

public class GeoStationService
{
    private readonly HttpClient _httpClient;
    private List<NearbyStation>? _cachedAreaStations;
    private double _cachedCenterLat;
    private double _cachedCenterLon;

    private static readonly string[] OverpassMirrors =
    {
        "https://overpass-api.de/api/interpreter",
        "https://overpass.kumi.systems/api/interpreter",
        "https://lz4.overpass-api.de/api/interpreter"
    };

    // Теги, у яких назва мережі може бути записана в OpenStreetMap
    private static readonly string[] BrandTagKeys =
    {
        "name", "brand", "operator",
        "name:uk", "name:en", "name:ru",
        "brand:uk", "brand:en", "brand:ru",
        "official_name", "short_name", "operator:uk"
    };

    public GeoStationService()
    {
        _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };
        _httpClient.DefaultRequestHeaders.Add("User-Agent", "AutoLogApp/1.0 (university-coursework)");
    }

    public async Task<(double Lat, double Lon, bool IsRealGps)> GetUserLocationAsync()
    {
        try
        {
            var request = new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(5));
            var location = await Geolocation.Default.GetLocationAsync(request);
            if (location != null)
                return (location.Latitude, location.Longitude, true);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"GPS недоступний: {ex.Message}");
        }

        // Резервна точка (центр Львова), якщо macOS не дав доступ до GPS
        return (49.8250, 24.0450, false);
    }

    public async Task<List<NearbyStation>> FindNearbyTopStationsAsync(double userLat, double userLon, int radiusMeters = 8000)
    {
        List<NearbyStation> rawStations;

        // Якщо точка в межах 4 км від останнього успішного пошуку — беремо з кешу (0 сек, без блокувань Overpass)
        if (_cachedAreaStations != null && _cachedAreaStations.Count > 0 &&
            CalculateDistanceKm(userLat, userLon, _cachedCenterLat, _cachedCenterLon) < 4.0)
        {
            rawStations = _cachedAreaStations.Select(s => new NearbyStation
            {
                Brand = s.Brand,
                Address = s.Address,
                Latitude = s.Latitude,
                Longitude = s.Longitude,
                DistanceKm = Math.Max(Math.Round(CalculateDistanceKm(userLat, userLon, s.Latitude, s.Longitude) * 1.25, 1), 0.2)
            }).ToList();
        }
        else
        {
            Log($"Пошук: Overpass, радіус {radiusMeters} м, точка {userLat:F5}, {userLon:F5}");
            rawStations = await SearchViaOverpassAsync(userLat, userLon, radiusMeters);

            if (rawStations.Count == 0)
            {
                Log("Overpass нічого не дав, вмикаю запасний Nominatim");
                rawStations = await SearchViaNominatimAsync(userLat, userLon);
                Log($"Nominatim: знайдено станцій: {rawStations.Count}");
            }

            if (rawStations.Select(s => s.Brand).Distinct().Count() >= 3)
            {
                _cachedAreaStations = rawStations;
                _cachedCenterLat = userLat;
                _cachedCenterLon = userLon;
            }
        }

        // Залишаємо по 2 найближчі АЗС кожного бренду
        return rawStations
            .GroupBy(s => s.Brand)
            .SelectMany(g => g.OrderBy(s => s.DistanceKm).Take(2))
            .OrderBy(s => s.DistanceKm)
            .ToList();
    }

    /// <summary>
    /// Опитує всі дзеркала Overpass одночасно (POST і GET) і бере першу успішну відповідь.
    /// Загальне очікування не більше 12 секунд замість 3 × 25.
    /// </summary>
    private async Task<List<NearbyStation>> SearchViaOverpassAsync(double userLat, double userLon, int radiusMeters)
    {
        string latStr = userLat.ToString(CultureInfo.InvariantCulture);
        string lonStr = userLon.ToString(CultureInfo.InvariantCulture);

        string query = $@"[out:json][timeout:20];
(
  nwr[""amenity""=""fuel""](around:{radiusMeters},{latStr},{lonStr});
);
out center tags;";

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(12));

        var tasks = new List<Task<List<NearbyStation>?>>();
        foreach (var mirror in OverpassMirrors)
        {
            tasks.Add(QueryOverpassAsync(mirror, query, useGet: false, userLat, userLon, cts.Token));
            tasks.Add(QueryOverpassAsync(mirror, query, useGet: true, userLat, userLon, cts.Token));
        }

        while (tasks.Count > 0)
        {
            var done = await Task.WhenAny(tasks);
            tasks.Remove(done);

            var parsed = await done;
            if (parsed is { Count: > 0 })
            {
                cts.Cancel(); // решту запитів зупиняємо
                return parsed;
            }
        }

        return new List<NearbyStation>();
    }

    private async Task<List<NearbyStation>?> QueryOverpassAsync(
        string mirror, string query, bool useGet, double userLat, double userLon, CancellationToken ct)
    {
        string mode = useGet ? "GET" : "POST";
        try
        {
            HttpResponseMessage response;
            if (useGet)
            {
                response = await _httpClient.GetAsync($"{mirror}?data={Uri.EscapeDataString(query)}", ct);
            }
            else
            {
                using var content = new FormUrlEncodedContent(new[]
                {
                    new KeyValuePair<string, string>("data", query)
                });
                response = await _httpClient.PostAsync(mirror, content, ct);
            }

            using (response)
            {
                if (!response.IsSuccessStatusCode)
                {
                    Log($"Overpass {mode} {mirror}: HTTP {(int)response.StatusCode}");
                    return null;
                }

                string json = await response.Content.ReadAsStringAsync(ct);
                var parsed = ParseOverpassResponse(json, userLat, userLon);
                Log($"Overpass {mode} {mirror}: OK, розпізнано станцій: {parsed.Count}");
                return parsed;
            }
        }
        catch (OperationCanceledException)
        {
            Log($"Overpass {mode} {mirror}: скасовано (немає відповіді за 12 с або вже є результат)");
            return null;
        }
        catch (Exception ex)
        {
            Log($"Overpass {mode} {mirror}: помилка {ex.GetType().Name}: {ex.Message}");
            return null;
        }
    }

    private async Task<List<NearbyStation>> SearchViaNominatimAsync(double userLat, double userLon)
    {
        var stations = new List<NearbyStation>();
        var inv = CultureInfo.InvariantCulture;

        // Квадрат ~10x10 км навколо позиції користувача
        double deltaLat = 0.08;
        double deltaLon = 0.12;
        string viewbox = $"{(userLon - deltaLon).ToString(inv)},{(userLat + deltaLat).ToString(inv)},{(userLon + deltaLon).ToString(inv)},{(userLat - deltaLat).ToString(inv)}";

        // Назви в OSM бувають і кирилицею, і латиницею, тому для OKKO та Укрнафти два варіанти
        var queries = new[]
        {
            ("UPG", "UPG"),
            ("OKKO", "ОККО"),
            ("OKKO", "OKKO"),
            ("WOG", "WOG"),
            ("Укрнафта", "Укрнафта"),
            ("Укрнафта", "UKRNAFTA")
        };

        foreach (var (brand, q) in queries)
        {
            int added = 0;
            try
            {
                // limit=40 (максимум Nominatim): результати не відсортовані за відстанню,
                // тому беремо багато і сортуємо самі
                string url = $"https://nominatim.openstreetmap.org/search?q={Uri.EscapeDataString(q)}&format=json&limit=40&bounded=1&viewbox={viewbox}&accept-language=uk";
                string json = await _httpClient.GetStringAsync(url);
                using var doc = JsonDocument.Parse(json);

                foreach (var el in doc.RootElement.EnumerateArray())
                {
                    string type = el.TryGetProperty("type", out var t) ? t.GetString() ?? "" : "";
                    string cls = el.TryGetProperty("class", out var c) ? c.GetString() ?? "" : "";
                    // Беремо тільки заправки (amenity=fuel) або об'єкти з назвою мережі
                    if (cls != "amenity" && type != "fuel") continue;

                    if (!double.TryParse(el.GetProperty("lat").GetString(), NumberStyles.Any, inv, out double lat) ||
                        !double.TryParse(el.GetProperty("lon").GetString(), NumberStyles.Any, inv, out double lon))
                        continue;

                    // Та сама станція могла прийти за двома написаннями назви
                    if (stations.Any(s => s.Brand == brand &&
                                          Math.Abs(s.Latitude - lat) < 0.0002 &&
                                          Math.Abs(s.Longitude - lon) < 0.0002))
                        continue;

                    string displayName = el.TryGetProperty("display_name", out var dn) ? dn.GetString() ?? "" : "";
                    string shortAddr = string.Join(", ", displayName.Split(',').Take(2)).Trim();

                    double distKm = Math.Round(CalculateDistanceKm(userLat, userLon, lat, lon) * 1.25, 1);

                    stations.Add(new NearbyStation
                    {
                        Brand = brand,
                        Address = string.IsNullOrWhiteSpace(shortAddr) ? "АЗС на карті" : shortAddr,
                        Latitude = lat,
                        Longitude = lon,
                        DistanceKm = Math.Max(distKm, 0.2)
                    });
                    added++;
                }

                Log($"Nominatim '{q}': додано {added}");
                await Task.Delay(1100); // обмеження Nominatim: не частіше 1 запиту на секунду
            }
            catch (Exception ex)
            {
                Log($"Nominatim ({q}): помилка {ex.GetType().Name}: {ex.Message}");
            }
        }

        return stations;
    }

    private static List<NearbyStation> ParseOverpassResponse(string json, double userLat, double userLon)
    {
        var stations = new List<NearbyStation>();
        var unmatched = new List<(double Dist, string Info)>();
        int totalFuel = 0;

        using var doc = JsonDocument.Parse(json);

        if (!doc.RootElement.TryGetProperty("elements", out var elements))
            return stations;

        foreach (var el in elements.EnumerateArray())
        {
            if (!el.TryGetProperty("tags", out var tags)) continue;
            totalFuel++;

            double lat = 0, lon = 0;
            if (el.TryGetProperty("lat", out var latEl) && el.TryGetProperty("lon", out var lonEl))
            {
                lat = latEl.GetDouble();
                lon = lonEl.GetDouble();
            }
            else if (el.TryGetProperty("center", out var center))
            {
                lat = center.GetProperty("lat").GetDouble();
                lon = center.GetProperty("lon").GetDouble();
            }
            else continue;

            string combined = string.Join(" ", BrandTagKeys.Select(k => GetTag(tags, k))).ToLowerInvariant();
            double distKm = Math.Round(CalculateDistanceKm(userLat, userLon, lat, lon) * 1.25, 1);

            string? matchedBrand = MatchTopBrand(combined);
            if (matchedBrand == null)
            {
                unmatched.Add((distKm,
                    $"name='{GetTag(tags, "name")}', brand='{GetTag(tags, "brand")}', operator='{GetTag(tags, "operator")}'"));
                continue;
            }

            string street = GetTag(tags, "addr:street");
            string house = GetTag(tags, "addr:housenumber");
            string address = !string.IsNullOrWhiteSpace(street) ? $"{street} {house}".Trim() : "АЗС на карті";

            stations.Add(new NearbyStation
            {
                Brand = matchedBrand,
                Address = address,
                Latitude = lat,
                Longitude = lon,
                DistanceKm = Math.Max(distKm, 0.2)
            });
        }

        // Діагностика: що саме повернув OpenStreetMap і що ми не розпізнали
        var log = new List<string>
        {
            $"[Geo] АЗС у відповіді: {totalFuel}, розпізнано: {stations.Count} " +
            $"({string.Join(", ", stations.GroupBy(s => s.Brand).Select(g => $"{g.Key}={g.Count()}"))})"
        };
        foreach (var u in unmatched.OrderBy(x => x.Dist).Take(15))
            log.Add($"[Geo] Не розпізнано ({u.Dist:F1} км): {u.Info}");
        foreach (var line in log) Log(line);

        return stations;
    }

    private static readonly List<string> GeoLog = new();
    private static readonly object LogLock = new();

    private static void Log(string message)
    {
        lock (LogLock)
        {
            GeoLog.Add($"{DateTime.Now:HH:mm:ss} {message}");
            if (GeoLog.Count > 300) GeoLog.RemoveRange(0, GeoLog.Count - 300);
            WriteGeoLog(GeoLog.ToArray());
        }
    }

    /// <summary>Пише діагностику у файл geo_debug.txt (консоль застосунку в терміналі не видно).</summary>
    private static void WriteGeoLog(IEnumerable<string> lines)
    {
        try
        {
            string path = Path.Combine(FileSystem.CacheDirectory, "geo_debug.txt");
            File.WriteAllLines(path, lines);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Geo] Не вдалося записати лог: {ex.Message}");
        }
    }

    private static string GetTag(JsonElement tags, string key)
        => tags.TryGetProperty(key, out var val) ? val.GetString() ?? "" : "";

    // Кириличні літери, схожі на латинські: у OSM назви часто вводять змішаним алфавітом
    private static string FoldLookalikes(string s) => s
        .Replace('о', 'o').Replace('к', 'k').Replace('р', 'p')
        .Replace('а', 'a').Replace('с', 'c').Replace('е', 'e');

    private static string? MatchTopBrand(string text)
    {
        string folded = FoldLookalikes(text);

        if (folded.Contains("upg")) return "UPG";
        // Галнафтогаз — компанія-власник мережі OKKO, іноді тільки вона вказана в operator
        if (folded.Contains("okko") || text.Contains("галнафтогаз") || folded.Contains("galnaftogaz")) return "OKKO";
        if (folded.Contains("wog") || text.Contains("вог")) return "WOG";
        if (text.Contains("укрнафта") || folded.Contains("ukrnafta")) return "Укрнафта";
        return null;
    }

    private static double CalculateDistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371.0;
        double dLat = (lat2 - lat1) * Math.PI / 180.0;
        double dLon = (lon2 - lon1) * Math.PI / 180.0;
        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                   Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0) *
                   Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }
}