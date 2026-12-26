using System.IO;
using System.Windows;
using ConfigSnap.Core.Services;
using ConfigSnap.Desktop.ViewModels;

namespace ConfigSnap.Desktop;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ThemeManager.Apply(ThemeMode.Dark);
        var window = new MainWindow
        {
            DataContext = new MainViewModel(
                new AppCatalogService(),
                new ConfigurationScanner(),
                Path.Combine(AppContext.BaseDirectory, "Data", "app-catalog.json"))
        };
        MainWindow = window;
        window.Show();
    }
}
