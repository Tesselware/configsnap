using System.Windows;
using System.Windows.Input;
using ConfigSnap.Desktop.ViewModels;

namespace ConfigSnap.Desktop;

public partial class MainWindow : Window
{
    private bool _initialized;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_initialized || DataContext is not MainViewModel viewModel)
        {
            return;
        }

        _initialized = true;
        await viewModel.InitializeAsync();
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel)
        {
            return;
        }

        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.R)
        {
            if (viewModel.RunScanCommand.CanExecute(null))
            {
                viewModel.RunScanCommand.Execute(null);
            }

            e.Handled = true;
            return;
        }

        if (Keyboard.Modifiers != ModifierKeys.None)
        {
            return;
        }

        var page = e.Key switch
        {
            Key.D1 => "Dashboard",
            Key.D2 => "Programs",
            Key.D3 => "Snapshots",
            Key.D4 => "Jobs",
            Key.D5 => "Settings",
            _ => string.Empty
        };

        if (!string.IsNullOrEmpty(page))
        {
            viewModel.CurrentPage = page;
            e.Handled = true;
        }
    }
}
