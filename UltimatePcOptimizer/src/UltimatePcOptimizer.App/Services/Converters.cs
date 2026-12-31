using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace UltimatePcOptimizer.App.Services;

/// <summary>Resolves a resource key (e.g. "StateError") to its Brush from app resources.</summary>
public sealed class KeyToBrushConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        if (value is string key && Application.Current?.TryFindResource(key) is Brush brush)
            return brush;
        return Brushes.Gray;
    }
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

/// <summary>Collapses when the bound int count is zero.</summary>
public sealed class CountToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) =>
        value is int n && n > 0 ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

/// <summary>True only for the default "home" section, so it starts selected.</summary>
public sealed class KeyIsHomeConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) =>
        value as string == "home";
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

/// <summary>Hides the element when the bound bool is true (used for the "à venir" tag).</summary>
public sealed class BoolToHiddenConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) =>
        value is true ? Visibility.Collapsed : Visibility.Visible;
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => Binding.DoNothing;
}
