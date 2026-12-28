using System.Windows;
using ConfigSnap.Desktop.ViewModels;

namespace ConfigSnap.Desktop.Dialogs;

public partial class CreateSnapshotWindow : Window
{
    public CreateSnapshotWindow(AppProfileViewModel profile)
    {
        InitializeComponent();
        ProfileText.Text = $"{profile.Name} · {profile.Category}";
        LabelBox.Text = $"Снимок {DateTime.Now:dd.MM.yyyy HH:mm}";
        LabelBox.SelectAll();
        LabelBox.Focus();
    }

    public string SnapshotLabel => LabelBox.Text.Trim();

    private void OnCancel(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void OnCreate(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(SnapshotLabel))
        {
            ErrorText.Text = "Введите название снимка.";
            ErrorText.Visibility = Visibility.Visible;
            LabelBox.Focus();
            return;
        }

        DialogResult = true;
    }
}
