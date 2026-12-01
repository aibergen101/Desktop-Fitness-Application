using System.Globalization;
using System.Windows.Data;

namespace FitApp.Converters;

/// <summary>True when the bound string is not empty (e.g. a photo has been chosen).</summary>
public class HasTextToBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        !string.IsNullOrEmpty(value as string);

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
