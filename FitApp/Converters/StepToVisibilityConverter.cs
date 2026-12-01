using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace FitApp.Converters;

/// <summary>
/// Shows an onboarding panel only on its own step.
/// Usage: Visibility="{Binding CurrentStep, Converter={StaticResource StepToVisibility}, ConverterParameter=2}"
/// </summary>
public class StepToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is int step && step.ToString() == parameter?.ToString() ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
