using AutoLog.Controls;
using Microsoft.Maui.Controls.Shapes;

namespace AutoLog.Views;

public static class BasePage
{
    public static void AttachMenu(ContentPage page)
    {
        bool isWrapped = false;
        bool isPhone = DeviceInfo.Idiom == DeviceIdiom.Phone;
        double topPad = 12;        
        Border? drawer = null;
        BoxView? backdrop = null;

        page.Appearing += (s, e) =>
        {
            if (isWrapped || page.Content == null) return;
            isWrapped = true;

            var originalContent = page.Content;

            var rootGrid = new Grid
            {
                RowDefinitions =
                {
                    new RowDefinition { Height = GridLength.Auto },
                    new RowDefinition { Height = GridLength.Star }
                },
                BackgroundColor = Color.FromArgb("#1E2433")
            };

            // 1. ВЕРХНЯ ПАНЕЛЬ
            var headerBorder = new Border
            {
                BackgroundColor = Color.FromArgb("#252D40"),
                Stroke = Color.FromArgb("#38435E"),
                StrokeThickness = 1,
                Padding = new Thickness(isPhone ? 16 : 24, topPad, isPhone ? 16 : 24, 12)
            };

            var headerGrid = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = GridLength.Auto },
                    new ColumnDefinition { Width = GridLength.Star }
                }
            };

            var leftStack = new VerticalStackLayout { Spacing = 8, HorizontalOptions = LayoutOptions.Start };

            var logoRow = new HorizontalStackLayout { Spacing = 10, VerticalOptions = LayoutOptions.Center };
            logoRow.Children.Add(new Border
            {
                BackgroundColor = Color.FromArgb("#0F172A"),
                WidthRequest = 32,
                HeightRequest = 32,
                Stroke = Color.FromArgb("#60A5FA"),
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = 9 },
                Content = new AppIcon { Icon = "Logo", TintColor = Color.FromArgb("#93C5FD"), Size = 20 }
            });
            logoRow.Children.Add(new Label
            {
                Text = "AutoLog",
                FontSize = 19,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#F8FAFC"),
                VerticalOptions = LayoutOptions.Center
            });

            var menuBtn = new Border
            {
                BackgroundColor = Color.FromArgb("#313B54"),
                Stroke = Color.FromArgb("#475577"),
                StrokeThickness = 1,
                Padding = new Thickness(14, 7),
                HorizontalOptions = LayoutOptions.Start,
                StrokeShape = new RoundRectangle { CornerRadius = 9 }
            };

            var menuBtnRow = new HorizontalStackLayout { Spacing = 8, VerticalOptions = LayoutOptions.Center };
            menuBtnRow.Children.Add(new AppIcon { Icon = "Menu", TintColor = Color.FromArgb("#60A5FA"), Size = 15 });
            menuBtnRow.Children.Add(new Label { Text = "Меню", FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#E2E8F0"), VerticalOptions = LayoutOptions.Center });
            menuBtn.Content = menuBtnRow;

            leftStack.Children.Add(logoRow);
            leftStack.Children.Add(menuBtn);

            var centerTitleStack = new VerticalStackLayout
            {
                HorizontalOptions = isPhone ? LayoutOptions.End : LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                Spacing = 2,
                Margin = isPhone ? new Thickness(8, 0, 0, 0) : new Thickness(-110, 0, 0, 0)
            };
            centerTitleStack.Children.Add(new Label
            {
                Text = "INTELLIGENT FLEET SYSTEM",
                FontSize = 10,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#60A5FA"),
                CharacterSpacing = 1.8,
                HorizontalOptions = isPhone ? LayoutOptions.End : LayoutOptions.Center
            });
            centerTitleStack.Children.Add(new Label
            {
                Text = page.Title ?? "Керування автопарком",
                FontSize = isPhone ? 15 : 17,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#F8FAFC"),
                HorizontalOptions = isPhone ? LayoutOptions.End : LayoutOptions.Center
            });

            headerGrid.Add(leftStack, 0, 0);
            headerGrid.Add(centerTitleStack, 1, 0);
            headerBorder.Content = headerGrid;

            // 2. ПРОЗОРА ЗОНА ЗАКРИТТЯ МЕНЮ
            backdrop = new BoxView
            {
                Color = Color.FromArgb("#55090D16"),
                BackgroundColor = Colors.Transparent,
                IsVisible = false
            };

            // 3. ВИСУВНЕ МЕНЮ ЗЛІВА
            drawer = BuildLeftDrawer(async () => await ToggleDrawerAsync(drawer, backdrop, false));

            var openTap = new TapGestureRecognizer();
            openTap.Tapped += async (sender, args) => await ToggleDrawerAsync(drawer, backdrop, true);
            menuBtn.GestureRecognizers.Add(openTap);

            var closeTap = new TapGestureRecognizer();
            closeTap.Tapped += async (sender, args) => await ToggleDrawerAsync(drawer, backdrop, false);
            backdrop.GestureRecognizers.Add(closeTap);

            rootGrid.Add(headerBorder, 0, 0);
            rootGrid.Add(originalContent, 0, 1);

            rootGrid.Add(backdrop, 0, 0);
            Grid.SetRowSpan(backdrop, 2);

            rootGrid.Add(drawer, 0, 0);
            Grid.SetRowSpan(drawer, 2);

            page.Content = rootGrid;
        };
    }

    private static async Task ToggleDrawerAsync(Border? drawer, BoxView? backdrop, bool open)
    {
        if (drawer == null || backdrop == null) return;
        if (open)
        {
            backdrop.IsVisible = true;
            await drawer.TranslateTo(0, 0, 250, Easing.CubicOut);
        }
        else
        {
            await drawer.TranslateTo(-310, 0, 200, Easing.CubicIn);
            backdrop.IsVisible = false;
        }
    }

    private static Border BuildLeftDrawer(Func<Task> closeAction)
    {
        var shell = AppShell.Instance;
        string userName = shell?.UserFullName ?? Preferences.Get("UserName", "Користувач");
        string userEmail = shell?.UserEmail ?? Preferences.Get("UserEmail", "user@autolog.ua");
        string initials = shell?.UserInitials ?? "U";
        double drawerTopPad = 24;

        var drawerGrid = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Star },
                new RowDefinition { Height = GridLength.Auto }
            }
        };

        var topRow = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            },
            Margin = new Thickness(0, 0, 0, 28)
        };

        var brandRow = new HorizontalStackLayout { Spacing = 10, VerticalOptions = LayoutOptions.Center };
        brandRow.Children.Add(new Border
        {
            BackgroundColor = Color.FromArgb("#0F172A"),
            WidthRequest = 36,
            HeightRequest = 36,
            Stroke = Color.FromArgb("#60A5FA"),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Content = new AppIcon { Icon = "Logo", TintColor = Color.FromArgb("#93C5FD"), Size = 20 }
        });
        var brandText = new VerticalStackLayout { Spacing = 1, VerticalOptions = LayoutOptions.Center };
        brandText.Children.Add(new Label { Text = "AutoLog", FontSize = 19, FontAttributes = FontAttributes.Bold, TextColor = Colors.White });
        brandText.Children.Add(new Label { Text = "Smart Fleet & Fuel", FontSize = 11, TextColor = Color.FromArgb("#94A3B8") });
        brandRow.Children.Add(brandText);

        var closeBtn = new Button
        {
            Text = "✕",
            BackgroundColor = Color.FromArgb("#313B54"),
            TextColor = Color.FromArgb("#CBD5E1"),
            WidthRequest = 34,
            HeightRequest = 34,
            CornerRadius = 9,
            Padding = 0
        };
        closeBtn.Clicked += async (s, e) => await closeAction();

        topRow.Add(brandRow, 0, 0);
        topRow.Add(closeBtn, 1, 0);

        var navStack = new VerticalStackLayout { Spacing = 6 };
        navStack.Children.Add(new Label { Text = "НАВІГАЦІЯ", FontSize = 11, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#64748B"), CharacterSpacing = 1.4, Margin = new Thickness(12, 0, 0, 8) });

        navStack.Children.Add(CreateNavItem("Car", "Мій автопарк", "VehiclesPage", shell?.ActiveRoute == "VehiclesPage", closeAction));
        navStack.Children.Add(CreateNavItem("Fuel", "Калькулятор АЗС", "OptimizerPage", shell?.ActiveRoute == "OptimizerPage", closeAction));
        navStack.Children.Add(CreateNavItem("Chart", "Аналітика та графіки", "AnalyticsPage", shell?.ActiveRoute == "AnalyticsPage", closeAction));
        navStack.Children.Add(CreateNavItem("Settings", "Параметри профілю", "SettingsPage", shell?.ActiveRoute == "SettingsPage", closeAction));

        // Нижній блок профілю
        var profileCard = new Border
        {
            BackgroundColor = Color.FromArgb("#2C364E"),
            Stroke = Color.FromArgb("#435170"),
            StrokeThickness = 1,
            Padding = 16,
            StrokeShape = new RoundRectangle { CornerRadius = 16 }
        };

        var profileStack = new VerticalStackLayout { Spacing = 12 };
        var userInfoGrid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = GridLength.Star }
            },
            ColumnSpacing = 12,
            VerticalOptions = LayoutOptions.Center
        };

        userInfoGrid.Add(new Border
        {
            BackgroundColor = Color.FromArgb("#3B82F6"),
            WidthRequest = 42,
            HeightRequest = 42,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 21 },
            Content = new Label { Text = initials, FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Colors.White, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
        }, 0, 0);

        var nameStack = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center };
        nameStack.Children.Add(new Label { Text = userName, FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = Colors.White, LineBreakMode = LineBreakMode.TailTruncation });
        nameStack.Children.Add(new Label { Text = userEmail, FontSize = 12, TextColor = Color.FromArgb("#CBD5E1"), LineBreakMode = LineBreakMode.TailTruncation });
        userInfoGrid.Add(nameStack, 1, 0);

        var logoutBorder = new Border
        {
            BackgroundColor = Color.FromArgb("#26EF4444"),
            Stroke = Color.FromArgb("#44EF4444"),
            StrokeThickness = 1,
            Padding = new Thickness(12, 9),
            StrokeShape = new RoundRectangle { CornerRadius = 10 }
        };
        var logoutRow = new HorizontalStackLayout { Spacing = 8, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        logoutRow.Children.Add(new AppIcon { Icon = "Logout", TintColor = Color.FromArgb("#FCA5A5"), Size = 15 });
        logoutRow.Children.Add(new Label { Text = "Вийти з акаунта", FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#FCA5A5"), VerticalOptions = LayoutOptions.Center });
        logoutBorder.Content = logoutRow;

        var logoutTap = new TapGestureRecognizer();
        logoutTap.Tapped += async (s, e) =>
        {
            await closeAction();
            shell?.LogoutCommand.Execute(null);
        };
        logoutBorder.GestureRecognizers.Add(logoutTap);

        profileStack.Children.Add(userInfoGrid);
        profileStack.Children.Add(logoutBorder);
        profileCard.Content = profileStack;

        drawerGrid.Add(topRow, 0, 0);
        drawerGrid.Add(navStack, 0, 1);
        drawerGrid.Add(profileCard, 0, 2);

        return new Border
        {
            WidthRequest = 290,
            HorizontalOptions = LayoutOptions.Start,
            BackgroundColor = Color.FromArgb("#232B3E"),
            Stroke = Color.FromArgb("#3E4C6D"),
            StrokeThickness = 1,
            TranslationX = -310,
            Padding = new Thickness(20, drawerTopPad, 20, 26),
            Content = drawerGrid
        };
    }

    private static Border CreateNavItem(string iconName, string title, string route, bool isActive, Func<Task> closeAction)
    {
        var pill = new Border
        {
            BackgroundColor = isActive ? Color.FromArgb("#293B82F6") : Colors.Transparent,
            Stroke = isActive ? Color.FromArgb("#553B82F6") : Colors.Transparent,
            StrokeThickness = 1,
            Padding = new Thickness(14, 12),
            StrokeShape = new RoundRectangle { CornerRadius = 12 }
        };

        var row = new HorizontalStackLayout
        {
            Spacing = 14,
            VerticalOptions = LayoutOptions.Center
        };

        row.Children.Add(new AppIcon
        {
            Icon = iconName,
            TintColor = isActive ? Color.FromArgb("#60A5FA") : Color.FromArgb("#94A3B8"),
            Size = 20
        });

        row.Children.Add(new Label
        {
            Text = title,
            FontSize = 14,
            FontAttributes = isActive ? FontAttributes.Bold : FontAttributes.None,
            TextColor = isActive ? Color.FromArgb("#93C5FD") : Color.FromArgb("#CBD5E1"),
            VerticalOptions = LayoutOptions.Center
        });

        pill.Content = row;

        var tap = new TapGestureRecognizer();
        tap.Tapped += async (s, e) =>
        {
            await closeAction();
            if (AppShell.Instance != null)
            {
                AppShell.Instance.ActiveRoute = route;
                await Shell.Current.GoToAsync($"///{route}");
            }
        };
        pill.GestureRecognizers.Add(tap);

        return pill;
    }
}