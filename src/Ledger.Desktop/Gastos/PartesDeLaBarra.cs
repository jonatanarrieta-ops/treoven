using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Ledger.Desktop.Gastos;

// Un total como ancho de columna: entre dos columnas, cada una ocupa lo que le toca.
public sealed class PartesDeLaBarra : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        new GridLength(value is decimal total ? (double)total : 0, GridUnitType.Star);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
