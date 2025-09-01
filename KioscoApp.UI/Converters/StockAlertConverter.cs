using System;
using System.Globalization;
using System.Windows.Data;

namespace KioscoApp.UI.Converters;

// Returns true when stock <= minimum
public class StockAlertConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 2) return false;
        if (values[0] is int stock && values[1] is int min)
        {
            return stock <= min;
        }
        // Try parse if boxed differently
        if (int.TryParse(values[0]?.ToString(), out var s) && int.TryParse(values[1]?.ToString(), out var m))
            return s <= m;
        return false;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
