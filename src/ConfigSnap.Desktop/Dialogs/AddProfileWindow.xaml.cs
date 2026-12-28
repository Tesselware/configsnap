using System.Windows;
using System.IO;
using ConfigSnap.Core.Models;
using Forms = System.Windows.Forms;

namespace ConfigSnap.Desktop.Dialogs;

public partial class AddProfileWindow : Window
{
    public AddProfileWindow()
    {
        InitializeComponent();
        NameBox.Focus();
    }

    public AppProfile? Profile { get; private set; }

    private void OnBrowse(object sender, RoutedEventArgs e)
    {
        using var dialog = new Forms.FolderBrowserDialog
        {
            Description = "Выберите папку с настройками программы",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = false
        };
        if (dialog.ShowDialog() == Forms.DialogResult.OK)
        {
            PathBox.Text = dialog.SelectedPath;
        }
    }

    private void OnCancel(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void OnAdd(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        var path = PathBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            ShowError("Введите название профиля.");
            return;
        }

        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
        {
            ShowError("Выберите существующую папку.");
            return;
        }

        Profile = new AppProfile
        {
            Id = $"custom-{Guid.NewGuid():N}",
            Name = name,
            Publisher = "Пользователь",
            Category = "Пользовательские",
            Description = "Пользовательский профиль ConfigSnap.",
            Paths =
            [
                new PathRule
                {
                    Label = "Папка настроек",
                    Path = path
                }
            ]
        };
        DialogResult = true;
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }
}
