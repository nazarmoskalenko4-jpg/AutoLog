using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using System.Windows.Input;
using AutoLog.Models;
using AutoLog.Services;

namespace AutoLog.ViewModels;

public class VehicleFilterChip : INotifyPropertyChanged
{
    public int? VehicleId { get; set; } // null = Усі авто
    public string Title { get; set; } = string.Empty;

    private bool _isSelected;
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            _isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ChipBg)));
        }
    }

    public string ChipBg => IsSelected ? "#3B82F6" : "#313B54";
    public event PropertyChangedEventHandler? PropertyChanged;
}

public class AnalyticsViewModel : INotifyPropertyChanged
{
    private readonly LocalDatabase _database;
    private List<Vehicle> _allVehicles = new();
    private List<FuelRecord> _allRecords = new();
    private int? _selectedVehicleId;

    public ObservableCollection<VehicleFilterChip> FilterChips { get; } = new();

    // 4 KPI-метрики
    private string _totalSpendDisplay = "0 грн";
    public string TotalSpendDisplay
    {
        get => _totalSpendDisplay;
        set { _totalSpendDisplay = value; OnPropertyChanged(nameof(TotalSpendDisplay)); }
    }

    private string _totalSpendSub = "0 заправок";
    public string TotalSpendSub
    {
        get => _totalSpendSub;
        set { _totalSpendSub = value; OnPropertyChanged(nameof(TotalSpendSub)); }
    }

    private string _costPerKmDisplay = "—";
    public string CostPerKmDisplay
    {
        get => _costPerKmDisplay;
        set { _costPerKmDisplay = value; OnPropertyChanged(nameof(CostPerKmDisplay)); }
    }

    private string _costPerKmSub = "Потрібно мін. 2 заправки";
    public string CostPerKmSub
    {
        get => _costPerKmSub;
        set { _costPerKmSub = value; OnPropertyChanged(nameof(CostPerKmSub)); }
    }

    private string _avgConsumptionDisplay = "—";
    public string AvgConsumptionDisplay
    {
        get => _avgConsumptionDisplay;
        set { _avgConsumptionDisplay = value; OnPropertyChanged(nameof(AvgConsumptionDisplay)); }
    }

    private string _avgConsumptionSub = "Паспорт: —";
    public string AvgConsumptionSub
    {
        get => _avgConsumptionSub;
        set { _avgConsumptionSub = value; OnPropertyChanged(nameof(AvgConsumptionSub)); }
    }

    private string _totalVolumeDisplay = "0 од.";
    public string TotalVolumeDisplay
    {
        get => _totalVolumeDisplay;
        set { _totalVolumeDisplay = value; OnPropertyChanged(nameof(TotalVolumeDisplay)); }
    }

    private string _totalVolumeSub = "Середня ціна: —";
    public string TotalVolumeSub
    {
        get => _totalVolumeSub;
        set { _totalVolumeSub = value; OnPropertyChanged(nameof(TotalVolumeSub)); }
    }

    private HtmlWebViewSource _chartsHtmlSource = new() { Html = "<html><body style='background:#1E2433;'></body></html>" };
    public HtmlWebViewSource ChartsHtmlSource
    {
        get => _chartsHtmlSource;
        set { _chartsHtmlSource = value; OnPropertyChanged(nameof(ChartsHtmlSource)); }
    }

    public ICommand LoadDataCommand { get; }
    public ICommand SelectVehicleFilterCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    public AnalyticsViewModel(LocalDatabase database)
    {
        _database = database;
        LoadDataCommand = new Command(async () => await LoadAnalyticsAsync());
        SelectVehicleFilterCommand = new Command<VehicleFilterChip>(chip =>
        {
            if (chip == null) return;
            _selectedVehicleId = chip.VehicleId;
            foreach (var c in FilterChips)
                c.IsSelected = c.VehicleId == _selectedVehicleId;
            RecalculateAndRender();
        });
    }

    private async Task LoadAnalyticsAsync()
    {
        _allVehicles = await _database.GetVehiclesAsync();
        _allRecords = await _database.GetAllFuelRecordsAsync();

        // Оновлюємо кнопки-фільтри автомобілів
        FilterChips.Clear();
        FilterChips.Add(new VehicleFilterChip
        {
            VehicleId = null,
            Title = "Усі авто",
            IsSelected = _selectedVehicleId == null
        });

        foreach (var v in _allVehicles)
        {
            FilterChips.Add(new VehicleFilterChip
            {
                VehicleId = v.Id,
                Title = $"{v.Make} {v.Model}",
                IsSelected = _selectedVehicleId == v.Id
            });
        }

        // Якщо раніше обране авто видалили — скидаємо на "Усі авто"
        if (_selectedVehicleId != null && !_allVehicles.Any(v => v.Id == _selectedVehicleId))
        {
            _selectedVehicleId = null;
            if (FilterChips.Count > 0) FilterChips[0].IsSelected = true;
        }

        RecalculateAndRender();
    }

    private void RecalculateAndRender()
    {
        var currency = Preferences.Get("Currency", "грн");
        string currSymbol = currency switch { "$ (USD)" => "$", "€ (EUR)" => "€", _ => "грн" };
        double rate = currency switch
        {
            "$ (USD)" => Preferences.Get("Rate_USD", 41.5),
            "€ (EUR)" => Preferences.Get("Rate_EUR", 45.0),
            _ => 1.0
        };
        if (rate <= 0) rate = 1.0;

        var distUnit = Preferences.Get("DistanceUnit", "км");
        double distFactor = distUnit == "милі" ? 0.621371 : 1.0;

        var records = _selectedVehicleId == null
            ? _allRecords
            : _allRecords.Where(r => r.VehicleId == _selectedVehicleId.Value).ToList();

        var vehicles = _selectedVehicleId == null
            ? _allVehicles
            : _allVehicles.Where(v => v.Id == _selectedVehicleId.Value).ToList();

        // 1. Загальні витрати та об'єм
        double totalSpendConverted = Math.Round(records.Sum(r => r.TotalCost) / rate, 2);
        double totalVolume = Math.Round(records.Sum(r => r.Quantity), 1);
        double avgPrice = totalVolume > 0 ? Math.Round(totalSpendConverted / totalVolume, 2) : 0;

        TotalSpendDisplay = $"{totalSpendConverted:N0} {currSymbol}";
        TotalSpendSub = $"За {records.Count} транзакцій";

        TotalVolumeDisplay = $"{totalVolume:F1} л/кВт";
        TotalVolumeSub = avgPrice > 0 ? $"Сер. ціна: {avgPrice:F2} {currSymbol}" : "Немає даних";

        // 2. Розрахунок циклів "від повного до повного" для динаміки витрати та вартості 1 км
        var consumptionPoints = new List<(DateTime Date, string Label, double Consumption)>();
        double totalCycleDistKm = 0;
        double totalCycleCostUah = 0;

        double fallbackDistKm = 0;
        double fallbackCostUah = 0;

        foreach (var group in records.GroupBy(r => r.VehicleId))
        {
            var sorted = group.OrderBy(r => r.Odometer).ThenBy(r => r.Id).ToList();
            if (sorted.Count >= 2)
            {
                double span = sorted.Last().Odometer - sorted.First().Odometer;
                if (span > 0)
                {
                    fallbackDistKm += span;
                    fallbackCostUah += sorted.Skip(1).Sum(r => r.TotalCost);
                }
            }

            int? lastFullOdo = null;
            double accQty = 0;
            double accCost = 0;

            foreach (var rec in sorted)
            {
                if (lastFullOdo == null)
                {
                    if (rec.IsFullFill)
                    {
                        lastFullOdo = rec.Odometer;
                        accQty = 0;
                        accCost = 0;
                    }
                }
                else
                {
                    accQty += rec.Quantity;
                    accCost += rec.TotalCost;

                    if (rec.IsFullFill)
                    {
                        double distKm = rec.Odometer - lastFullOdo.Value;
                        if (distKm > 0)
                        {
                            double consPer100 = Math.Round((accQty / (distKm * distFactor)) * 100.0, 1);
                            consumptionPoints.Add((rec.Date, $"{rec.Date:dd.MM} ({rec.Odometer})", consPer100));
                            totalCycleDistKm += distKm;
                            totalCycleCostUah += accCost;
                        }
                        lastFullOdo = rec.Odometer;
                        accQty = 0;
                        accCost = 0;
                    }
                }
            }
        }

        // Вартість 1 км (або 1 милі)
        double effectiveDist = (totalCycleDistKm > 0 ? totalCycleDistKm : fallbackDistKm) * distFactor;
        double effectiveCost = (totalCycleDistKm > 0 ? totalCycleCostUah : fallbackCostUah) / rate;

        if (effectiveDist > 0)
        {
            double costPerUnitDist = Math.Round(effectiveCost / effectiveDist, 2);
            CostPerKmDisplay = $"{costPerUnitDist:F2} {currSymbol}/{distUnit}";
            CostPerKmSub = $"На основі {effectiveDist:F0} {distUnit} пробігу";
        }
        else
        {
            CostPerKmDisplay = "—";
            CostPerKmSub = "Потрібно мін. 2 заправки з різним пробігом";
        }

        // Середня реальна витрата vs паспортна
        double passportAvg = vehicles.Count > 0
            ? Math.Round(vehicles.Average(v => v.FuelConsumption > 0 ? v.FuelConsumption : 7.5), 1)
            : 0;

        string consUnitLabel = distUnit == "милі" ? "л/100 миль" : "л/100 км";

        if (consumptionPoints.Count > 0)
        {
            double realAvg = Math.Round(consumptionPoints.Average(p => p.Consumption), 1);
            double diff = Math.Round(realAvg - passportAvg, 1);
            string diffSign = diff > 0 ? $"+{diff:F1}" : $"{diff:F1}";
            AvgConsumptionDisplay = $"{realAvg:F1} {consUnitLabel}";
            AvgConsumptionSub = passportAvg > 0 ? $"Паспорт: {passportAvg:F1} ({diffSign})" : $"За {consumptionPoints.Count} циклів";
        }
        else
        {
            AvgConsumptionDisplay = "—";
            AvgConsumptionSub = passportAvg > 0 ? $"Паспортна норма: {passportAvg:F1}" : "Додайте 2 повні заправки";
        }

        // 3. Дані для Графіка 1: Витрати по місяцях
        var ukCulture = new CultureInfo("uk-UA");
        var monthlyGroups = records
            .GroupBy(r => new { r.Date.Year, r.Date.Month })
            .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
            .TakeLast(12)
            .Select(g => new
            {
                Label = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMM yyyy", ukCulture),
                Value = Math.Round(g.Sum(r => r.TotalCost) / rate, 2)
            })
            .ToList();

        // 4. Дані для Графіка 2: Розподіл витрат по мережах АЗС
        var stationGroups = records
            .GroupBy(r => string.IsNullOrWhiteSpace(r.StationName) ? "Інша АЗС" : r.StationName.Trim())
            .Select(g => new
            {
                Name = g.Key,
                Value = Math.Round(g.Sum(r => r.TotalCost) / rate, 2),
                Color = GetStationColor(g.Key)
            })
            .OrderByDescending(x => x.Value)
            .ToList();

        // 5. Дані для Графіка 3: Динаміка реальної витрати
        var orderedConsumption = consumptionPoints.OrderBy(p => p.Date).ToList();

        var chartPayload = new
        {
            currency = currSymbol,
            consUnit = consUnitLabel,
            monthlyLabels = monthlyGroups.Select(m => m.Label).ToArray(),
            monthlyValues = monthlyGroups.Select(m => m.Value).ToArray(),
            stationLabels = stationGroups.Select(s => s.Name).ToArray(),
            stationValues = stationGroups.Select(s => s.Value).ToArray(),
            stationColors = stationGroups.Select(s => s.Color).ToArray(),
            consLabels = orderedConsumption.Select(c => c.Label).ToArray(),
            consValues = orderedConsumption.Select(c => c.Consumption).ToArray(),
            passportLine = passportAvg
        };

        string jsonPayload = JsonSerializer.Serialize(chartPayload);
        ChartsHtmlSource = new HtmlWebViewSource
        {
            Html = BuildChartsHtml(jsonPayload)
        };
    }

    private static string GetStationColor(string name)
    {
        var lower = name.ToLowerInvariant();
        if (lower.Contains("upg")) return "#10B981";
        if (lower.Contains("okko") || lower.Contains("окко")) return "#22C55E";
        if (lower.Contains("wog")) return "#84CC16";
        if (lower.Contains("укрнафта")) return "#3B82F6";
        return "#8B5CF6";
    }

    private static string BuildChartsHtml(string jsonData)
    {
        const string template = @"<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8' />
    <meta name='viewport' content='width=device-width, initial-scale=1.0'>
    <script src='https://cdn.jsdelivr.net/npm/chart.js@4.4.1/dist/chart.umd.min.js'></script>
    <style>
        * { box-sizing: border-box; }
        html, body {
            margin: 0;
            padding: 0;
            background: #1E2433;
            color: #F8FAFC;
            font-family: -apple-system, BlinkMacSystemFont, 'SF Pro Text', sans-serif;
        }
        .grid-top {
            display: grid;
            grid-template-columns: 1.4fr 1fr;
            gap: 16px;
            margin-bottom: 16px;
        }
        @media (max-width: 680px) {
            .grid-top { grid-template-columns: 1fr; }
        }
        .card {
            background: #283147;
            border: 1px solid #3B4764;
            border-radius: 16px;
            padding: 18px 20px;
        }
        .card-title {
            font-size: 11px;
            font-weight: 700;
            letter-spacing: 1px;
            text-transform: uppercase;
            color: #94A3B8;
            margin: 0 0 14px 0;
        }
        .chart-wrap {
            position: relative;
            height: 240px;
            width: 100%;
        }
        .chart-wrap-line {
            position: relative;
            height: 230px;
            width: 100%;
        }
        .empty {
            height: 100%;
            display: flex;
            align-items: center;
            justify-content: center;
            color: #94A3B8;
            font-size: 13px;
            text-align: center;
            padding: 16px;
        }
    </style>
</head>
<body>
    <div class='grid-top'>
        <div class='card'>
            <div class='card-title'>◈ Витрати на пальне по місяцях</div>
            <div class='chart-wrap' id='monthlyBox'><canvas id='monthlyChart'></canvas></div>
        </div>
        <div class='card'>
            <div class='card-title'>❖ Розподіл витрат за мережами АЗС</div>
            <div class='chart-wrap' id='stationBox'><canvas id='stationChart'></canvas></div>
        </div>
    </div>

    <div class='card'>
        <div class='card-title'>✦ Динаміка реальної витрати пального vs Паспортна норма</div>
        <div class='chart-wrap-line' id='consBox'><canvas id='consChart'></canvas></div>
    </div>

    <script>
        const data = __DATA_JSON__;

        if (typeof Chart === 'undefined') {
            document.body.innerHTML = '<div class=""card""><div class=""empty"">Для відображення графіків Chart.js потрібне підключення до інтернету.</div></div>';
        } else {
            Chart.defaults.color = '#CBD5E1';
            Chart.defaults.borderColor = '#33405E';

            // 1. Графік витрат по місяцях (Bar)
            if (data.monthlyLabels.length === 0) {
                document.getElementById('monthlyBox').innerHTML = '<div class=""empty"">Додайте заправки, щоб побачити помісячну динаміку витрат</div>';
            } else {
                new Chart(document.getElementById('monthlyChart'), {
                    type: 'bar',
                    data: {
                        labels: data.monthlyLabels,
                        datasets: [{
                            label: 'Витрати (' + data.currency + ')',
                            data: data.monthlyValues,
                            backgroundColor: '#3B82F6',
                            hoverBackgroundColor: '#60A5FA',
                            borderRadius: 8,
                            maxBarThickness: 42
                        }]
                    },
                    options: {
                        responsive: true,
                        maintainAspectRatio: false,
                        plugins: { legend: { display: false } },
                        scales: {
                            y: { beginAtZero: true, grid: { color: '#33405E' } },
                            x: { grid: { display: false } }
                        }
                    }
                });
            }

            // 2. Розподіл по мережах АЗС (Doughnut)
            if (data.stationLabels.length === 0) {
                document.getElementById('stationBox').innerHTML = '<div class=""empty"">Немає даних про заправки на АЗС</div>';
            } else {
                new Chart(document.getElementById('stationChart'), {
                    type: 'doughnut',
                    data: {
                        labels: data.stationLabels,
                        datasets: [{
                            data: data.stationValues,
                            backgroundColor: data.stationColors,
                            borderColor: '#283147',
                            borderWidth: 3
                        }]
                    },
                    options: {
                        responsive: true,
                        maintainAspectRatio: false,
                        cutout: '62%',
                        plugins: {
                            legend: {
                                position: 'right',
                                labels: { color: '#E2E8F0', boxWidth: 12, padding: 12 }
                            },
                            tooltip: {
                                callbacks: {
                                    label: ctx => ' ' + ctx.label + ': ' + ctx.parsed + ' ' + data.currency
                                }
                            }
                        }
                    }
                });
            }

            // 3. Динаміка реальної витрати vs Паспортна норма (Line)
            if (data.consLabels.length === 0) {
                document.getElementById('consBox').innerHTML = '<div class=""empty"">Додайте щонайменше 2 заправки «до повного бака», щоб побудувати графік реальної витрати</div>';
            } else {
                const datasets = [{
                    label: 'Реальна витрата (' + data.consUnit + ')',
                    data: data.consValues,
                    borderColor: '#34D399',
                    backgroundColor: 'rgba(52, 211, 153, 0.16)',
                    borderWidth: 3,
                    pointRadius: 5,
                    pointBackgroundColor: '#34D399',
                    tension: 0.35,
                    fill: true
                }];

                if (data.passportLine > 0) {
                    datasets.push({
                        label: 'Паспортна норма (' + data.passportLine + ')',
                        data: data.consLabels.map(() => data.passportLine),
                        borderColor: '#FBBF24',
                        borderWidth: 2,
                        borderDash: [6, 6],
                        pointRadius: 0,
                        fill: false
                    });
                }

                new Chart(document.getElementById('consChart'), {
                    type: 'line',
                    data: { labels: data.consLabels, datasets: datasets },
                    options: {
                        responsive: true,
                        maintainAspectRatio: false,
                        plugins: {
                            legend: { position: 'top', labels: { color: '#E2E8F0' } }
                        },
                        scales: {
                            y: { beginAtZero: false, grid: { color: '#33405E' } },
                            x: { grid: { display: false } }
                        }
                    }
                });
            }
        }
    </script>
</body>
</html>";

        return template.Replace("__DATA_JSON__", jsonData);
    }

    protected virtual void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}