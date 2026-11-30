using System.Globalization;
using System.Windows.Data;

namespace FitApp.Converters;

/// <summary>
/// Turns true into false and back. Used for two-choice toggles bound to one bool,
/// e.g. "kg" is checked when UseLbs is false.
/// </summary>
public class InverseBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is bool b && !b;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is bool b && !b;
}
