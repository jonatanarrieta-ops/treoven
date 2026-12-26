using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Ivranoq.Desktop.Gastos;

public sealed class TotalAAnchoDeColumna : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        new GridLength(value is decimal total ? (double)total : 0, GridUnitType.Star);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
