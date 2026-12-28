using System.Globalization;
using System.Windows;
using System.Windows.Data;
using ConfigSnap.Core.Models;
using Binding = System.Windows.Data.Binding;

namespace ConfigSnap.Desktop;

public sealed class PageVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return string.Equals(value?.ToString(), parameter?.ToString(), StringComparison.OrdinalIgnoreCase)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class BooleanToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var isVisible = value is bool boolean && boolean;
        if (string.Equals(parameter?.ToString(), "invert", StringComparison.OrdinalIgnoreCase))
        {
            isVisible = !isVisible;
        }

        return isVisible ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class RestoreChangeKindConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is RestoreChangeKind kind
            ? kind switch
            {
                RestoreChangeKind.Create => "Создать",
                RestoreChangeKind.Overwrite => "Заменить",
                RestoreChangeKind.Unchanged => "Без изменений",
                RestoreChangeKind.MissingSource => "Источник отсутствует",
                RestoreChangeKind.Conflict => "Конфликт",
                _ => "Изменение"
            }
            : string.Empty;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}
