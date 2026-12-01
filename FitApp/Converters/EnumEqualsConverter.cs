using System.Globalization;
using System.Windows.Data;

namespace FitApp.Converters;

/// <summary>
/// Lets a group of RadioButtons choose one enum value.
/// Each button passes its own value as the parameter, e.g. ConverterParameter=Lunch:
///  - Convert: the button is checked when the bound value equals its parameter.
///  - ConvertBack: when the button gets checked, the bound value becomes its parameter.
/// Used for the Breakfast / Lunch / Dinner / Snack toggle on the Nutrition page.
/// </summary>
public class EnumEqualsConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value?.ToString() == parameter?.ToString();

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is true && parameter != null
            ? Enum.Parse(targetType, parameter.ToString()!)
            : Binding.DoNothing; // unchecking a button changes nothing; checking another one does
}
