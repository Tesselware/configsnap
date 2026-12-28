using System.Windows;
using ConfigSnap.Core.Models;
using ConfigSnap.Desktop.ViewModels;

namespace ConfigSnap.Desktop.Dialogs;

public partial class RestorePreviewWindow : Window
{
    public RestorePreviewWindow(RestorePreview preview, bool createSafetySnapshot = true)
    {
        InitializeComponent();
        DataContext = new RestorePreviewDialogViewModel(preview, createSafetySnapshot);
    }

    public bool CreateSafetySnapshot => ((RestorePreviewDialogViewModel)DataContext).CreateSafetySnapshot;

    private void OnCancel(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void OnRestore(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }
}

public sealed class RestorePreviewDialogViewModel : ObservableObject
{
    private bool _createSafetySnapshot = true;

    public RestorePreviewDialogViewModel(RestorePreview preview, bool createSafetySnapshot)
    {
        Preview = preview;
        _createSafetySnapshot = createSafetySnapshot;
    }

    public RestorePreview Preview { get; }
    public string ProfileName => Preview.ProfileName;
    public int CreateCount => Preview.CreateCount;
    public int OverwriteCount => Preview.OverwriteCount;
    public int UnchangedCount => Preview.UnchangedCount;
    public int ConflictCount => Preview.ConflictCount;
    public IReadOnlyList<RestoreChange> Changes => Preview.Changes;
    public bool HasNoConflicts => !Preview.HasBlockingConflicts;

    public bool CreateSafetySnapshot
    {
        get => _createSafetySnapshot;
        set => SetProperty(ref _createSafetySnapshot, value);
    }
}
