using System.IO;
using System.Windows;
using ConfigSnap.Core.Persistence;
using ConfigSnap.Core.Services;
using ConfigSnap.Desktop.ViewModels;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;
using MessageBoxButton = System.Windows.MessageBoxButton;
using MessageBoxImage = System.Windows.MessageBoxImage;

namespace ConfigSnap.Desktop;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ThemeManager.Apply(ThemeMode.Dark);
        var storageRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Tesselware",
            "ConfigSnap");
        ConfigSnapDatabase database;
        try
        {
            database = new ConfigSnapDatabase(Path.Combine(storageRoot, "configsnap.db"));
            database.Initialize();
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"Не удалось открыть локальное хранилище ConfigSnap.\n\n{exception.Message}",
                "ConfigSnap",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
            return;
        }
        var window = new MainWindow
        {
            DataContext = new MainViewModel(
                new AppCatalogService(),
                new ConfigurationScanner(),
                database,
                new SnapshotManager(database, storageRoot),
                Path.Combine(AppContext.BaseDirectory, "Data", "app-catalog.json"))
        };
        MainWindow = window;
        window.Show();
    }
}
