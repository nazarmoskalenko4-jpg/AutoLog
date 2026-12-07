# AutoLog

**AutoLog** — це кросплатформний застосунок для моніторингу витрат автовласника та оптимізації вибору пального на основі .NET MAUI + SQLite.

Функціонал:
- керування **автопарком** (додавання авто з вбудованого каталогу або вручну, підтримка ДВЗ, гібридів та електромобілів);
- ведення **журналу заправок** із розрахунком реальної витрати пального («від повного до повного бака») та вартості 1 км пробігу;
- **гео-оптимізатор АЗС** на інтерактивній карті з урахуванням актуальних цін (`UPG`, `OKKO`, `WOG`, `Укрнафта`) та витрат пального на дорогу;
- **модуль порад** щодо вибору пального залежно від особливостей двигуна (`Turbo`, `GDI/TSI`, `DPF`);
- **аналітика та графіки** витрат по місяцях, розподілу за мережами АЗС і динаміки витрати пального.

---

## Технологічний стек

- **C# / .NET 8**
- **.NET MAUI** (архітектурний патерн **MVVM**)
- **SQLite** + ORM **sqlite-net-pcl**
- **Leaflet.js** + **OpenStreetMap** (`Overpass API`, `Nominatim`) у `WebView`
- **Chart.js** у `WebView`
- Вбудований каталог авто у форматі JSON (`cars_catalog.json`)

---

## Структура проєкту

```text
AutoLog/
├── Controls/                       # Допоміжні елементи інтерфейсу
│   └── AppIcon.cs                  # Векторні іконки застосунку
│
├── Converters/                     # Конвертери значень для XAML
│   └── NullToBoolConverter.cs      # Приховування порожніх полів
│
├── Models/                         # Моделі бази даних (SQLite)
│   ├── FuelRecord.cs               # Запис про заправку / зарядку
│   ├── User.cs                     # Локальний профіль користувача
│   └── Vehicle.cs                  # Параметри автомобіля та двигуна
│
├── Resources/                      # Ресурси застосунку
│   └── Raw/
│       └── cars_catalog.json       # Довідник популярних моделей авто
│
├── Services/                       # Бізнес-логіка та зовнішні API
│   ├── CarCatalogService.cs        # Зчитування каталогу авто з JSON
│   ├── FuelMarketService.cs        # Завантаження актуальних цін АЗС
│   ├── GeoStationService.cs        # GPS та пошук АЗС на OpenStreetMap
│   ├── LocalDatabase.cs            # Робота з локальною БД SQLite
│   ├── OptimizationService.cs      # Розрахунок вигоди поїздки на АЗС
│   ├── RecommendationService.cs    # Формування порад для типу двигуна
│   └── SettingsService.cs          # Налаштування одиниць виміру
│
├── ViewModels/                     # Логіка подання (MVVM)
│   ├── AddFuelRecordViewModel.cs   # Додавання та редагування заправок
│   ├── AddVehicleViewModel.cs      # Конфігурація та додавання авто
│   ├── AnalyticsViewModel.cs       # Підготовка статистики та графіків
│   ├── AuthViewModel.cs            # Вхід та реєстрація користувача
│   ├── FuelHistoryViewModel.cs     # Історія заправок та реальна витрата
│   ├── OptimizerViewModel.cs       # Гео-оптимізатор та карта Leaflet.js
│   ├── SettingsViewModel.cs        # Налаштування профілю та валюти
│   └── VehiclesViewModel.cs        # Головний екран автопарку та АЗС
│
├── Views/                          # Сторінки інтерфейсу (XAML)
│   ├── AddFuelRecordPage.xaml      # Форма додавання заправки
│   ├── AddVehiclePage.xaml         # Конфігуратор автомобіля
│   ├── AnalyticsPage.xaml          # Графіки та статистика витрат
│   ├── AuthPage.xaml               # Вхід та реєстрація
│   ├── BasePage.cs                 # Базова сторінка з навігацією
│   ├── FuelHistoryPage.xaml        # Сервісний журнал та поради
│   ├── OptimizerPage.xaml          # Гео-оптимізатор і карта АЗС
│   ├── SettingsPage.xaml           # Налаштування профілю
│   └── VehiclesPage.xaml           # Головний екран автопарку
│
├── .gitignore                      # Список ігнорування Git
├── App.xaml                        # Глобальні стилі та ресурси
├── AutoLog.csproj                  # Конфігурація проєкту та залежності
└── MauiProgram.cs                  # Точка входу та реєстрація сервісів
```

---

## Запуск проєкту

# Відновлення пакетів
```
dotnet restore
```

# Запуск на macOS
```
dotnet run -f net8.0-maccatalyst17.0
```

# Запуск на симуляторі iOS
```
dotnet build -t:Run -f net8.0-ios
```

# Запуск на Android
```
dotnet build -t:Run -f net8.0-android
```

# Запуск на Windows
```
dotnet run -f net8.0-windows10.0.19041.0
```
