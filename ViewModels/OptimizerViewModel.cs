using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Text;
using System.Windows.Input;
using AutoLog.Services;

namespace AutoLog.ViewModels;

public class OptimizerViewModel : INotifyPropertyChanged
{
    private readonly FuelMarketService _fuelMarketService;
    private readonly GeoStationService _geoStationService;
    private readonly LocalDatabase _database;

    public ObservableCollection<NearbyStation> RankedStations { get; } = new();

    private double _fuelConsumption = 8.0;
    public double FuelConsumption
    {
        get => _fuelConsumption;
        set { _fuelConsumption = value; OnPropertyChanged(nameof(FuelConsumption)); }
    }

    private double _refillVolume = 40;
    public double RefillVolume
    {
        get => _refillVolume;
        set { _refillVolume = value; OnPropertyChanged(nameof(RefillVolume)); }
    }

    private double? _customLat;
private double? _customLon;

public async Task SetCustomLocationAsync(double lat, double lon)
{
    _customLat = lat;
    _customLon = lon;
    await AnalyzeNearbyStationsAsync();
}

    private string _selectedFuelType = "А-95";
    public string SelectedFuelType
    {
        get => _selectedFuelType;
        set
        {
            _selectedFuelType = value;
            OnPropertyChanged(nameof(SelectedFuelType));
            OnPropertyChanged(nameof(A95Bg));
            OnPropertyChanged(nameof(A95PlusBg));
            OnPropertyChanged(nameof(DpBg));
            OnPropertyChanged(nameof(GasBg));
        }
    }

    public string A95Bg => SelectedFuelType == "А-95" ? "#3B82F6" : "#313B54";
    public string A95PlusBg => SelectedFuelType == "А-95+" ? "#8B5CF6" : "#313B54";
    public string DpBg => SelectedFuelType == "ДП" ? "#F59E0B" : "#313B54";
    public string GasBg => SelectedFuelType == "Газ" ? "#10B981" : "#313B54";

    private string _verdictTitle = "Натисніть «Знайти найвигіднішу АЗС», щоб проаналізувати карту";
    public string VerdictTitle
    {
        get => _verdictTitle;
        set { _verdictTitle = value; OnPropertyChanged(nameof(VerdictTitle)); }
    }

    private string _verdictSubtitle = "Програма визначить ваше розташування, завантажить живі ціни та врахує витрату пального на дорогу.";
    public string VerdictSubtitle
    {
        get => _verdictSubtitle;
        set { _verdictSubtitle = value; OnPropertyChanged(nameof(VerdictSubtitle)); }
    }

    private string _locationStatus = "Геолокація готова до пошуку";
    public string LocationStatus
    {
        get => _locationStatus;
        set { _locationStatus = value; OnPropertyChanged(nameof(LocationStatus)); }
    }

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            _isBusy = value;
            OnPropertyChanged(nameof(IsBusy));
            OnPropertyChanged(nameof(SearchButtonText));
        }
    }

    public string SearchButtonText => IsBusy ? "Пошук АЗС..." : "Знайти найвигіднішу АЗС";

    private HtmlWebViewSource _mapHtmlSource = new() { Html = "<html><body style='background:#1E2433;color:#94A3B8;font-family:sans-serif;display:flex;align-items:center;justify-content:center;height:100vh;margin:0;'>Натисніть кнопку пошуку, щоб відкрити карту АЗС</body></html>" };
    public HtmlWebViewSource MapHtmlSource
    {
        get => _mapHtmlSource;
        set { _mapHtmlSource = value; OnPropertyChanged(nameof(MapHtmlSource)); }
    }

    public ICommand SelectFuelCommand { get; }
    public ICommand FindBestStationCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    public OptimizerViewModel(FuelMarketService fuelMarketService, GeoStationService geoStationService, LocalDatabase database)
    {
        _fuelMarketService = fuelMarketService;
        _geoStationService = geoStationService;
        _database = database;

        SelectFuelCommand = new Command<string>((fuel) => SelectedFuelType = fuel);
        FindBestStationCommand = new Command(async () => await AnalyzeNearbyStationsAsync());

        _ = LoadDefaultVehicleConsumptionAsync();
    }

    private async Task LoadDefaultVehicleConsumptionAsync()
    {
        var vehicles = await _database.GetVehiclesAsync();
        if (vehicles.Count > 0 && vehicles[0].FuelConsumption > 0)
        {
            FuelConsumption = vehicles[0].FuelConsumption;
        }
    }

    private async Task AnalyzeNearbyStationsAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        LocationStatus = "Визначаємо геолокацію та шукаємо АЗС навколо...";

        try
        {
            // 1. Отримуємо координати користувача
           double userLat, userLon;
if (_customLat.HasValue && _customLon.HasValue)
{
    userLat = _customLat.Value;
    userLon = _customLon.Value;
    LocationStatus = $"● Обрана точка на карті ({userLat:F4}, {userLon:F4})";
}
else
{
    var (gpsLat, gpsLon, isRealGps) = await _geoStationService.GetUserLocationAsync();
    userLat = gpsLat;
    userLon = gpsLon;
    LocationStatus = isRealGps
        ? $"● GPS активний ({userLat:F4}, {userLon:F4})"
        : $"● Резервна локація ({userLat:F4}, {userLon:F4}) — клікніть по карті для уточнення";
}

            // 2. Паралельно шукаємо АЗС на карті та завантажуємо живі ціни
            var stationsTask = _geoStationService.FindNearbyTopStationsAsync(userLat, userLon);
            var pricesTask = _fuelMarketService.GetNumericPricesUahAsync();
            await Task.WhenAll(stationsTask, pricesTask);

            var nearbyStations = stationsTask.Result;
            var livePrices = pricesTask.Result;

            var evaluated = new List<NearbyStation>();

            foreach (var st in nearbyStations)
            {
                if (!livePrices.TryGetValue(st.Brand, out var brandPrices) ||
                    !brandPrices.TryGetValue(SelectedFuelType, out double price))
                {
                    continue;
                }

                // Розрахунок повної вартості: заправка + спалене пальне на дорогу туди й назад
                double fuelForTrip = (FuelConsumption / 100.0) * (st.DistanceKm * 2.0);
                double tripCost = Math.Round(fuelForTrip * price, 1);
                double totalEffectiveCost = Math.Round((RefillVolume * price) + tripCost, 1);

                st.PricePerLiter = price;
                st.TripFuelCost = tripCost;
                st.TotalEffectiveCost = totalEffectiveCost;
                st.IsBestChoice = false;
                evaluated.Add(st);
            }

           if (evaluated.Count == 0)
            {
                VerdictTitle = "Не вдалося знайти АЗС із цінами на обране пальне";
                VerdictSubtitle = "Спробуйте інший тип пального або перевірте підключення до інтернету.";
                MapHtmlSource = new HtmlWebViewSource
                {
                    Html = BuildLeafletMapHtml(userLat, userLon, new List<NearbyStation>())
                };
                return;
            }

            // Знаходимо найближчу АЗС (для порівняння економії)
            var nearest = evaluated.OrderBy(s => s.DistanceKm).First();

            // Сортуємо за повною економічною вигодою (найменша повна сума зверху)
            var sortedByBenefit = evaluated.OrderBy(s => s.TotalEffectiveCost).ToList();
            var best = sortedByBenefit[0];
            best.IsBestChoice = true;

            foreach (var st in sortedByBenefit)
            {
                st.SavingsVsNearest = Math.Round(nearest.TotalEffectiveCost - st.TotalEffectiveCost, 1);
            }

            RankedStations.Clear();
            foreach (var st in sortedByBenefit)
                RankedStations.Add(st);

            // Формуємо вердикт алгоритму
            if (best == nearest)
            {
                VerdictTitle = $"★ Найвигідніше: {best.Brand} ({best.DistanceKm:F1} км) — {best.PricePerLiter:F2} грн/л";
                VerdictSubtitle = $"Це найближча АЗС, і їхати далі немає сенсу. Повна вартість з дорогою: {best.TotalEffectiveCost:F0} грн.";
            }
            else
            {
                VerdictTitle = $"★ Найвигідніше: {best.Brand} ({best.DistanceKm:F1} км) — економія {best.SavingsVsNearest:F0} грн";
                VerdictSubtitle = $"Вигідніше за найближчу {nearest.Brand} ({nearest.DistanceKm:F1} км, {nearest.PricePerLiter:F2} грн/л) навіть з урахуванням дороги (+{best.TripFuelCost:F1} грн).";
            }

            // 3. Генеруємо інтерактивну карту Leaflet.js
            MapHtmlSource = new HtmlWebViewSource
            {
                Html = BuildLeafletMapHtml(userLat, userLon, sortedByBenefit)
            };
        }
        catch (Exception ex)
        {
            VerdictTitle = "Помилка аналізу";
            VerdictSubtitle = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static string BuildLeafletMapHtml(double userLat, double userLon, List<NearbyStation> stations)
    {
        var inv = CultureInfo.InvariantCulture;
        var markersJs = new StringBuilder();

        // Компактна SVG-іконка паливної колонки для маркерів
        const string fuelSvg = "<svg width=\"14\" height=\"14\" viewBox=\"0 0 24 24\" fill=\"white\"><path d=\"M19.77 7.23l.01-.01-3.72-3.72L15 4.56l2.11 2.11c-.94.36-1.61 1.26-1.61 2.33 0 1.38 1.12 2.5 2.5 2.5.36 0 .69-.08 1-.21v7.21c0 .55-.45 1-1 1s-1-.45-1-1V14c0-1.1-.9-2-2-2h-1V5c0-1.1-.9-2-2-2H6c-1.1 0-2 .9-2 2v16h10v-7.5h1.5v5c0 1.38 1.12 2.5 2.5 2.5s2.5-1.12 2.5-2.5V9c0-.69-.28-1.32-.73-1.77zM12 10H6V5h6v5z\"/></svg>";

        foreach (var st in stations)
        {
            string pinColor = st.IsBestChoice ? "#10B981" : "#EF4444";
            string badge = st.IsBestChoice ? "<span style=\"color:#10B981;font-weight:bold;\">★ НАЙВИГІДНІША</span><br/>" : "";
            string popup = $"{badge}<b>{st.Brand}</b><br/>{st.Address}<br/>Ціна: <b>{st.PricePerLiter:F2} грн/л</b><br/>Відстань: {st.DistanceKm:F1} км<br/>Разом з дорогою: <b>{st.TotalEffectiveCost:F0} грн</b>";

            string htmlPin = $@"<div class=""station-pin""><div class=""pin-circle"" style=""background:{pinColor};"">{fuelSvg}</div><div class=""pin-label""><b>{st.Brand}</b><span>{st.PricePerLiter:F2}</span></div></div>";

            markersJs.AppendLine($@"
                var m = L.marker([{st.Latitude.ToString(inv)}, {st.Longitude.ToString(inv)}], {{
                    icon: L.divIcon({{
                        className: 'custom-div-icon',
                        html: '{htmlPin}',
                        iconSize: [110, 32],
                        iconAnchor: [16, 16]
                    }})
                }}).addTo(map).bindPopup('{popup.Replace("'", "\\'")}');
                bounds.push([{st.Latitude.ToString(inv)}, {st.Longitude.ToString(inv)}]);");
        }

        return $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8' />
    <meta name='viewport' content='width=device-width, initial-scale=1.0'>
    <link rel='stylesheet' href='https://unpkg.com/leaflet@1.9.4/dist/leaflet.css' />
    <script src='https://unpkg.com/leaflet@1.9.4/dist/leaflet.js'></script>
    <style>
        html, body, #map {{ height: 100%; width: 100%; margin: 0; padding: 0; background: #e5e7eb; font-family: -apple-system, BlinkMacSystemFont, sans-serif; }}
        .custom-div-icon {{ background: transparent; border: none; }}
        .station-pin {{ display: flex; align-items: center; gap: 5px; white-space: nowrap; }}
        .pin-circle {{ width: 28px; height: 28px; border-radius: 50%; display: flex; align-items: center; justify-content: center; border: 2px solid #ffffff; box-shadow: 0 2px 6px rgba(0,0,0,0.35); flex-shrink: 0; }}
        .pin-label {{ background: rgba(255,255,255,0.94); color: #111827; padding: 2px 7px; border-radius: 6px; font-size: 11px; line-height: 1.2; box-shadow: 0 1px 4px rgba(0,0,0,0.25); display: flex; flex-direction: column; }}
        .pin-label span {{ color: #4b5563; font-size: 10px; font-weight: 600; }}
        .user-dot {{ width: 16px; height: 16px; background: #2563EB; border: 3px solid #ffffff; border-radius: 50%; box-shadow: 0 0 0 6px rgba(37,99,235,0.25); }}
    </style>
</head>
<body>
    <div id='map'></div>
    <script>
        var map = L.map('map').setView([{userLat.ToString(inv)}, {userLon.ToString(inv)}], 13);
       L.tileLayer('https://mt1.google.com/vt/lyrs=m&x={{x}}&y={{y}}&z={{z}}&hl=uk', {{
            attribution: '&copy; Google Maps',
            maxZoom: 20
        }}).addTo(map);

        var bounds = [[{userLat.ToString(inv)}, {userLon.ToString(inv)}]];

        // Точка користувача (синя з білою обводкою)
        L.marker([{userLat.ToString(inv)}, {userLon.ToString(inv)}], {{
            icon: L.divIcon({{
                className: 'custom-div-icon',
                html: '<div class=""user-dot""></div>',
                iconSize: [22, 22],
                iconAnchor: [11, 11]
            }})
        }}).addTo(map).bindPopup('<b>Ваше розташування</b>');

        {markersJs}

        if (bounds.length > 1) {{
            map.fitBounds(bounds, {{ padding: [45, 45] }});
        }}
        map.on('click', function(e) {{
    window.location.href = 'autolog://setloc?lat=' + e.latlng.lat.toFixed(5) + '&lon=' + e.latlng.lng.toFixed(5);
}});
    </script>
</body>
</html>";
    }
    protected virtual void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}