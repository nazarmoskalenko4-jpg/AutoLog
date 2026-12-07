using AutoLog.ViewModels;

namespace AutoLog.Views;

public partial class OptimizerPage : ContentPage
{
    public OptimizerPage(OptimizerViewModel viewModel)
    {
        InitializeComponent();
        BasePage.AttachMenu(this);
        BindingContext = viewModel;
    }

    private async void OnMapNavigating(object sender, WebNavigatingEventArgs e)
{
    if (e.Url != null && e.Url.StartsWith("autolog://setloc"))
    {
        e.Cancel = true;
        var uri = new Uri(e.Url);
        var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
        if (double.TryParse(query["lat"], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double lat) &&
            double.TryParse(query["lon"], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double lon))
        {
            if (BindingContext is OptimizerViewModel vm)
            {
                await vm.SetCustomLocationAsync(lat, lon);
            }
        }
    }
}
}