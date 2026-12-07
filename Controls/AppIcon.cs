using Microsoft.Maui.Controls.Shapes;
using MauiPath = Microsoft.Maui.Controls.Shapes.Path;

namespace AutoLog.Controls;

public class AppIcon : ContentView
{
    private static readonly PathGeometryConverter GeometryConverter = new();

    private static readonly Dictionary<string, string> Paths = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Car"] = "M 5,11 L 7,5.5 C 7.3,4.6 8.1,4 9,4 L 15,4 C 15.9,4 16.7,4.6 17,5.5 L 19,11 M 3,13 C 3,11.9 3.9,11 5,11 L 19,11 C 20.1,11 21,11.9 21,13 L 21,17 C 21,17.6 20.6,18 20,18 L 4,18 C 3.4,18 3,17.6 3,17 Z M 5,18 L 5,20 L 8,20 L 8,18 M 16,18 L 16,20 L 19,20 L 19,18 M 6.5,14.5 L 8,14.5 M 16,14.5 L 17.5,14.5",
        ["Fuel"] = "M 4,21 L 4,5 C 4,3.9 4.9,3 6,3 L 13,3 C 14.1,3 15,3.9 15,5 L 15,21 M 2,21 L 17,21 M 7,6 L 12,6 L 12,10 L 7,10 Z M 15,12 L 17,12 C 18.1,12 19,12.9 19,14 L 19,17.5 C 19,18.6 19.9,19.5 21,19.5 C 22.1,19.5 23,18.6 23,17.5 L 23,9 L 20,6",
        ["Chart"] = "M 3,3 L 3,20 C 3,20.6 3.4,21 4,21 L 21,21 M 8,17 L 8,12 M 13,17 L 13,7 M 18,17 L 18,10",
        ["Settings"] = "M 12,9 A 3,3 0 1,0 12,15 A 3,3 0 1,0 12,9 M 19.4,15 A 1.65,1.65 0 0,0 19.73,16.82 L 19.79,16.88 A 2,2 0 1,1 16.96,19.71 L 16.9,19.65 A 1.65,1.65 0 0,0 15.08,19.32 A 1.65,1.65 0 0,0 14.08,20.83 L 14.08,21 A 2,2 0 1,1 10.08,21 L 10.08,20.91 A 1.65,1.65 0 0,0 9,19.4 A 1.65,1.65 0 0,0 7.18,19.73 L 7.12,19.79 A 2,2 0 1,1 4.29,16.96 L 4.35,16.9 A 1.65,1.65 0 0,0 4.68,15.08 A 1.65,1.65 0 0,0 3.17,14.08 L 3,14.08 A 2,2 0 1,1 3,10.08 L 3.09,10.08 A 1.65,1.65 0 0,0 4.6,9 A 1.65,1.65 0 0,0 4.27,7.18 L 4.21,7.12 A 2,2 0 1,1 7.04,4.29 L 7.1,4.35 A 1.65,1.65 0 0,0 8.92,4.68 L 9,4.68 A 1.65,1.65 0 0,0 10,3.17 L 10,3 A 2,2 0 1,1 14,3 L 14,3.09 A 1.65,1.65 0 0,0 15,4.6 A 1.65,1.65 0 0,0 16.82,4.27 L 16.88,4.21 A 2,2 0 1,1 19.71,7.04 L 19.65,7.1 A 1.65,1.65 0 0,0 19.32,8.92 L 19.32,9 A 1.65,1.65 0 0,0 20.83,10 L 21,10 A 2,2 0 1,1 21,14 L 20.91,14 A 1.65,1.65 0 0,0 19.4,15 Z",
        ["Bolt"] = "M 13,2 L 4,14 L 12,14 L 11,22 L 20,10 L 12,10 Z",
        ["Gauge"] = "M 4.5,18 A 9,9 0 1,1 19.5,18 M 12,14 L 16,10 M 12,13 A 1.2,1.2 0 1,0 12,15.4 A 1.2,1.2 0 1,0 12,13",
        ["Wallet"] = "M 19,7 L 19,5 C 19,3.9 18.1,3 17,3 L 5,3 C 3.9,3 3,3.9 3,5 L 3,19 C 3,20.1 3.9,21 5,21 L 19,21 C 20.1,21 21,20.1 21,19 L 21,9 C 21,7.9 20.1,7 19,7 L 5,7 M 16,14 L 18,14",
        ["Trending"] = "M 22,7 L 13.5,15.5 L 8.5,10.5 L 2,17 M 16,7 L 22,7 L 22,13",
        ["Droplet"] = "M 12,2.7 L 6.3,8.3 A 8,8 0 1,0 17.7,8.3 Z",
        ["Leaf"] = "M 11,20 A 7,7 0 0,1 9.8,6.1 C 15.5,5 17,4.5 19,2 C 20,4 21,6.2 21,10 C 21,15.5 16.2,20 11,20 Z M 2,21 C 2,18 3.9,15.6 7.1,15 C 9.5,14.5 12,13 13,12",
        ["Grid"] = "M 3,3 L 10,3 L 10,10 L 3,10 Z M 14,3 L 21,3 L 21,10 L 14,10 Z M 14,14 L 21,14 L 21,21 L 14,21 Z M 3,14 L 10,14 L 10,21 L 3,21 Z",
        ["FileText"] = "M 14,2 L 6,2 C 4.9,2 4,2.9 4,4 L 4,20 C 4,21.1 4.9,22 6,22 L 18,22 C 19.1,22 20,21.1 20,20 L 20,8 Z M 14,2 L 14,8 L 20,8 M 8,13 L 16,13 M 8,17 L 13,17",
        ["Cpu"] = "M 6,6 L 18,6 L 18,18 L 6,18 Z M 9,9 L 15,9 L 15,15 L 9,15 Z M 9,2 L 9,6 M 15,2 L 15,6 M 9,18 L 9,22 M 15,18 L 15,22 M 2,9 L 6,9 M 2,15 L 6,15 M 18,9 L 22,9 M 18,15 L 22,15",
        ["Wind"] = "M 17.7,7.7 A 2.5,2.5 0 1,1 19.6,12 L 2,12 M 9.6,4.6 A 2,2 0 1,1 11,8 L 2,8 M 12.6,19.4 A 2,2 0 1,0 14,16 L 2,16",
        ["Sliders"] = "M 4,6 L 20,6 M 4,12 L 20,12 M 4,18 L 20,18 M 8,4 L 8,8 M 16,10 L 16,14 M 10,16 L 10,20",
        ["Shield"] = "M 12,2 L 4,5 L 4,11 C 4,16.5 7.4,21 12,22 C 16.6,21 20,16.5 20,11 L 20,5 Z M 9,12 L 11,14 L 15,10",
        ["Menu"] = "M 3,6 L 21,6 M 3,12 L 21,12 M 3,18 L 21,18",
        ["Tag"] = "M 20.6,13.4 L 13.4,20.6 C 12.6,21.4 11.4,21.4 10.6,20.6 L 2,12 L 2,2 L 12,2 L 20.6,10.6 C 21.4,11.4 21.4,12.6 20.6,13.4 Z M 7,6.5 A 0.6,0.6 0 1,0 7,7.7 A 0.6,0.6 0 1,0 7,6.5",
        ["Logout"] = "M 9,21 L 5,21 C 3.9,21 3,20.1 3,19 L 3,5 C 3,3.9 3.9,3 5,3 L 9,3 M 16,17 L 21,12 L 16,7 M 21,12 L 9,12",
        ["Receipt"] = "M 4,2 L 4,22 L 6,21 L 8,22 L 10,21 L 12,22 L 14,21 L 16,22 L 18,21 L 20,22 L 20,2 L 18,3 L 16,2 L 14,3 L 12,2 L 10,3 L 8,2 L 6,3 Z M 8,8 L 16,8 M 8,12 L 16,12 M 8,16 L 13,16",
        ["Star"] = "M 12,2 L 15.09,8.26 L 22,9.27 L 17,14.14 L 18.18,21.02 L 12,17.77 L 5.82,21.02 L 7,14.14 L 2,9.27 L 8.91,8.26 Z",
        ["Search"] = "M 11,4 A 7,7 0 1,0 11,18 A 7,7 0 1,0 11,4 M 16,16 L 20.5,20.5",
        ["MapPin"] = "M 20,10 C 20,15 12,22 12,22 C 12,22 4,15 4,10 A 8,8 0 1,1 20,10 Z M 12,7.5 A 2.5,2.5 0 1,0 12,12.5 A 2.5,2.5 0 1,0 12,7.5",
        ["Logo"] = "M 2.6,11.4 A 9.4,9.4 0 0,1 21.4,11.4 M 12,11.4 L 16.2,7.2 M 4,19.8 L 2.6,19.8 C 2.2,19.8 2,19.3 2.2,18.7 C 2.5,17.8 3.8,17.4 6.2,17.2 L 9.2,15.5 C 10.6,14.8 13.4,14.8 15.3,15.5 L 18.7,17.2 C 20.3,17.4 21.5,18 21.8,18.8 C 22,19.4 21.8,19.8 21.3,19.8 L 19.8,19.8 M 8.4,19.8 L 15.3,19.8 M 4.6,19.8 A 1.6,1.6 0 1,0 7.8,19.8 A 1.6,1.6 0 1,0 4.6,19.8 M 16,19.8 A 1.6,1.6 0 1,0 19.2,19.8 A 1.6,1.6 0 1,0 16,19.8"
    };

    public static readonly BindableProperty IconProperty = BindableProperty.Create(
        nameof(Icon), typeof(string), typeof(AppIcon), "Car", propertyChanged: OnPropChanged);

    public static readonly BindableProperty TintColorProperty = BindableProperty.Create(
        nameof(TintColor), typeof(Color), typeof(AppIcon), Color.FromArgb("#94A3B8"), propertyChanged: OnPropChanged);

    public static readonly BindableProperty SizeProperty = BindableProperty.Create(
        nameof(Size), typeof(double), typeof(AppIcon), 18.0, propertyChanged: OnPropChanged);

    public string Icon
    {
        get => (string)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public Color TintColor
    {
        get => (Color)GetValue(TintColorProperty);
        set => SetValue(TintColorProperty, value);
    }

    public double Size
    {
        get => (double)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    public AppIcon()
    {
        InputTransparent = true;
        HorizontalOptions = LayoutOptions.Center;
        VerticalOptions = LayoutOptions.Center;
        Rebuild();
    }

    private static void OnPropChanged(BindableObject bindable, object oldValue, object newValue)
        => ((AppIcon)bindable).Rebuild();

    private void Rebuild()
    {
        WidthRequest = Size;
        HeightRequest = Size;

        if (string.IsNullOrWhiteSpace(Icon) || !Paths.TryGetValue(Icon, out var data))
            data = Paths["Car"];

        try
        {
            var geometry = GeometryConverter.ConvertFromInvariantString(data) as Geometry;
            Content = new MauiPath
            {
                Data = geometry,
                Stroke = new SolidColorBrush(TintColor),
                StrokeThickness = Size >= 22 ? 1.9 : 1.7,
                StrokeLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Fill = Brush.Transparent,
                Aspect = Stretch.Uniform,
                WidthRequest = Size,
                HeightRequest = Size,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };
        }
        catch { }
    }
}