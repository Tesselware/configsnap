using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using ConfigSnap.Desktop.Dialogs;
using ConfigSnap.Desktop.ViewModels;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using MessageBox = System.Windows.MessageBox;
using MessageBoxButton = System.Windows.MessageBoxButton;
using MessageBoxImage = System.Windows.MessageBoxImage;
using MessageBoxResult = System.Windows.MessageBoxResult;
using SaveFileDialog = Microsoft.Win32.SaveFileDialog;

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
        viewModel.CreateSnapshotRequested += OnCreateSnapshotRequested;
        viewModel.RestoreSnapshotRequested += OnRestoreSnapshotRequested;
        viewModel.DeleteSnapshotRequested += OnDeleteSnapshotRequested;
        viewModel.AddProfileRequested += OnAddProfileRequested;
        viewModel.DeleteProfileRequested += OnDeleteProfileRequested;
        viewModel.ExportSnapshotRequested += OnExportSnapshotRequested;
        await viewModel.InitializeAsync();
    }

    protected override void OnClosed(EventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            viewModel.CreateSnapshotRequested -= OnCreateSnapshotRequested;
            viewModel.RestoreSnapshotRequested -= OnRestoreSnapshotRequested;
            viewModel.DeleteSnapshotRequested -= OnDeleteSnapshotRequested;
            viewModel.AddProfileRequested -= OnAddProfileRequested;
            viewModel.DeleteProfileRequested -= OnDeleteProfileRequested;
            viewModel.ExportSnapshotRequested -= OnExportSnapshotRequested;
        }

        base.OnClosed(e);
    }

    private async void OnCreateSnapshotRequested(AppProfileViewModel profile)
    {
        if (DataContext is not MainViewModel viewModel)
        {
            return;
        }

        var dialog = new CreateSnapshotWindow(profile) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            await viewModel.CreateSnapshotAsync(profile, dialog.SnapshotLabel);
        }
    }

    private async void OnRestoreSnapshotRequested(SnapshotViewModel snapshot)
    {
        if (DataContext is not MainViewModel viewModel)
        {
            return;
        }

        try
        {
            var preview = await viewModel.PreviewRestoreAsync(snapshot);
            var dialog = new RestorePreviewWindow(preview, viewModel.CreateSafetySnapshots) { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                await viewModel.RestoreSnapshotAsync(snapshot, dialog.CreateSafetySnapshot);
            }
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, "Preview восстановления", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void OnDeleteSnapshotRequested(SnapshotViewModel snapshot)
    {
        if (DataContext is not MainViewModel viewModel)
        {
            return;
        }

        var result = MessageBox.Show(
            this,
            $"Удалить снимок «{snapshot.Label}»? Архив будет удален из локального хранилища.",
            "Удаление снимка",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (result == MessageBoxResult.Yes)
        {
            await viewModel.DeleteSnapshotAsync(snapshot);
        }
    }

    private async void OnAddProfileRequested()
    {
        if (DataContext is not MainViewModel viewModel)
        {
            return;
        }

        var dialog = new AddProfileWindow { Owner = this };
        if (dialog.ShowDialog() == true && dialog.Profile is not null)
        {
            await viewModel.AddProfileAsync(dialog.Profile);
        }
    }

    private async void OnDeleteProfileRequested(AppProfileViewModel profile)
    {
        if (DataContext is not MainViewModel viewModel)
        {
            return;
        }

        var result = MessageBox.Show(
            this,
            $"Удалить пользовательский профиль «{profile.Name}»? Снимки этого профиля останутся в истории.",
            "Удаление профиля",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (result == MessageBoxResult.Yes)
        {
            await viewModel.DeleteProfileAsync(profile);
        }
    }

    private async void OnExportSnapshotRequested(SnapshotViewModel snapshot)
    {
        if (DataContext is not MainViewModel viewModel)
        {
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Экспортировать снимок",
            Filter = "ConfigSnap ZIP|*.zip",
            FileName = $"{snapshot.Label}.zip",
            AddExtension = true,
            OverwritePrompt = true
        };
        if (dialog.ShowDialog(this) == true)
        {
            await viewModel.ExportSnapshotAsync(snapshot, dialog.FileName);
        }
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

        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.B)
        {
            if (viewModel.FirstAvailableProfile is not null
                && viewModel.RequestCreateSnapshotCommand.CanExecute(viewModel.FirstAvailableProfile))
            {
                viewModel.RequestCreateSnapshotCommand.Execute(viewModel.FirstAvailableProfile);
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
