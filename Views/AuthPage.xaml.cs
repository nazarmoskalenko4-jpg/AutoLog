using AutoLog.ViewModels;

namespace AutoLog.Views;

public partial class AuthPage : ContentPage
{
    public AuthPage(AuthViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        LoadAuthBackground();
    }

    private void LoadAuthBackground()
    {
        try
        {
            var assembly = typeof(AuthPage).Assembly;
            var resName = assembly.GetManifestResourceNames()
                .FirstOrDefault(r => r.Contains("auth_bg", StringComparison.OrdinalIgnoreCase));

            if (resName == null)
            {
                Console.WriteLine("[AutoLog] Ресурс auth_bg не знайдено у збірці.");
                return;
            }

            using var stream = assembly.GetManifestResourceStream(resName);
            if (stream == null) return;

            string ext = Path.GetExtension(resName);
            string cachePath = Path.Combine(FileSystem.CacheDirectory, $"auth_bg_render{ext}");

            using (var fs = File.Create(cachePath))
                stream.CopyTo(fs);

            BgImage.Source = ImageSource.FromFile(cachePath);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[AutoLog] Помилка фону: {ex.Message}");
        }
    }
}