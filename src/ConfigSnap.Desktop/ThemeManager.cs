using System.Windows;
using Application = System.Windows.Application;

namespace ConfigSnap.Desktop;

public enum ThemeMode
{
    Dark,
    Light
}

public static class ThemeManager
{
    private static readonly string ThemeMarker = "/Resources/Theme.";

    public static void Apply(ThemeMode mode)
    {
        if (Application.Current is null)
        {
            return;
        }

        var dictionaries = Application.Current.Resources.MergedDictionaries;
        foreach (var dictionary in dictionaries.Where(dictionary => dictionary.Source?.OriginalString.Contains(ThemeMarker, StringComparison.OrdinalIgnoreCase) == true).ToList())
        {
            dictionaries.Remove(dictionary);
        }

        dictionaries.Add(new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/ConfigSnap;component/Resources/Theme.{mode}.xaml", UriKind.Absolute)
        });
    }
}
