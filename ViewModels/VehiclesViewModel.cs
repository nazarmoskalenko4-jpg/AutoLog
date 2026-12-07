using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using AutoLog.Models;
using AutoLog.Services;
using AutoLog.Views;

namespace AutoLog.ViewModels;

public class VehiclesViewModel : INotifyPropertyChanged
{
    private readonly LocalDatabase _database;
    private readonly FuelMarketService _fuelMarketService;

    public ObservableCollection<Vehicle> Vehicles { get; set; } = new();
    public ObservableCollection<StationWidgetInfo> FuelStations { get; set; } = new();

    private string _pricesStatusText = "Оновлення цін...";
    public string PricesStatusText
    {
        get => _pricesStatusText;
        set { _pricesStatusText = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PricesStatusText))); }
    }

    public string WelcomeMessage
    {
        get
        {
            var name = Preferences.Get("UserName", "");
            return string.IsNullOrWhiteSpace(name) ? "Ваш розумний гараж" : $"Вітаємо, {name}";
        }
    }

    public int TotalVehiclesCount => Vehicles.Count;
    public int EvCount => Vehicles.Count(v => v.EngineType != null && v.EngineType.Contains("EV"));
    public int IceAndHybridCount => Vehicles.Count - EvCount;
    private string _averageFleetConsumption = "—";
    public string AverageFleetConsumption
    {
        get => _averageFleetConsumption;
        set
        {
            _averageFleetConsumption = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AverageFleetConsumption)));
        }
    }

    public ICommand LoadDataCommand { get; }
    public ICommand AddVehicleCommand { get; }
    public ICommand VehicleSelectedCommand { get; }
    public ICommand DeleteVehicleCommand { get; }
    public ICommand EditVehicleCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    public VehiclesViewModel(LocalDatabase database, FuelMarketService fuelMarketService)
    {
        _database = database;
        _fuelMarketService = fuelMarketService;

        LoadDataCommand = new Command(async () => await LoadDashboardData());
        AddVehicleCommand = new Command(async () => await Shell.Current.GoToAsync(nameof(AddVehiclePage)));
        VehicleSelectedCommand = new Command<Vehicle>(async (v) => await GoToFuelHistory(v));
        DeleteVehicleCommand = new Command<Vehicle>(async (v) => await DeleteVehicle(v));
        EditVehicleCommand = new Command<Vehicle>(async (v) =>
        {
            if (v == null) return;
            var navParam = new Dictionary<string, object> { { "Vehicle", v } };
            await Shell.Current.GoToAsync(nameof(AddVehiclePage), navParam);
        });
    }

    private async Task LoadDashboardData()
    {
        // 1. Завантажуємо авто користувача
        var list = await _database.GetVehiclesAsync();
        Vehicles.Clear();
        foreach (var v in list)
            Vehicles.Add(v);

        var allRecords = await _database.GetAllFuelRecordsAsync();
        AverageFleetConsumption = CalculateRealAverageConsumption(allRecords);

        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(WelcomeMessage)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TotalVehiclesCount)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EvCount)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IceAndHybridCount)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AverageFleetConsumption)));

        // 2. Завантажуємо віджети Топ-4 АЗС (ціни + оновлені рейтинги)
        var stations = await _fuelMarketService.GetStationsDashboardAsync(_database);
        FuelStations.Clear();
        foreach (var st in stations)
            FuelStations.Add(st);

        PricesStatusText = _fuelMarketService.IsLiveDataLoaded
          ? "● Live ціни (index.minfin.com.ua)"
          : "● Немає зв'язку з сервером цін";
    }

    private async Task GoToFuelHistory(Vehicle vehicle)
    {
        if (vehicle == null) return;
        var navigationParameter = new Dictionary<string, object> { { "Vehicle", vehicle } };
        await Shell.Current.GoToAsync("FuelHistoryPage", navigationParameter);
    }

    private async Task DeleteVehicle(Vehicle vehicle)
    {
        if (vehicle == null) return;
        bool answer = await Shell.Current.DisplayAlert("Підтвердження", $"Ви дійсно хочете видалити {vehicle.Make} {vehicle.Model}?", "Так", "Ні");
        if (answer)
        {
            await _database.DeleteVehicleAsync(vehicle);
            await LoadDashboardData();
        }
    }

    private string CalculateRealAverageConsumption(List<FuelRecord> allRecords)
    {
        var distUnit = Preferences.Get("DistanceUnit", "км");
        double distFactor = distUnit == "милі" ? 0.621371 : 1.0;
        string unitLabel = distUnit == "милі" ? "л/100 миль" : "л/100 км";

        var consumptions = new List<double>();

        foreach (var group in allRecords.GroupBy(r => r.VehicleId))
        {
            var sorted = group.OrderBy(r => r.Odometer).ThenBy(r => r.Id).ToList();
            int? lastFullOdo = null;
            double accQty = 0;

            foreach (var rec in sorted)
            {
                if (lastFullOdo == null)
                {
                    if (rec.IsFullFill)
                    {
                        lastFullOdo = rec.Odometer;
                        accQty = 0;
                    }
                }
                else
                {
                    accQty += rec.Quantity;
                    if (rec.IsFullFill)
                    {
                        double distKm = rec.Odometer - lastFullOdo.Value;
                        if (distKm > 0)
                            consumptions.Add((accQty / (distKm * distFactor)) * 100.0);

                        lastFullOdo = rec.Odometer;
                        accQty = 0;
                    }
                }
            }
        }

        if (consumptions.Count > 0)
            return $"{Math.Round(consumptions.Average(), 1):F1} {unitLabel}";

        return "—";
    }
}