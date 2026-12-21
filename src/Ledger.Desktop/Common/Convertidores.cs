using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace Ledger.Desktop.Common;

public sealed class MonedaConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is decimal valor ? FormatoMoneda.Formatear(valor) : null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

// Carga una imagen del disco sin dejar el archivo bloqueado (OnLoad) y congelada, para usar poca memoria.
public sealed class ImagenDesdeArchivoConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string ruta || !File.Exists(ruta))
        {
            return null;
        }

        var imagen = new BitmapImage();
        imagen.BeginInit();
        imagen.UriSource = new Uri(ruta);
        imagen.CacheOption = BitmapCacheOption.OnLoad;
        if (parameter is string ancho && int.TryParse(ancho, NumberStyles.Integer, CultureInfo.InvariantCulture, out int pixeles))
        {
            imagen.DecodePixelWidth = pixeles;
        }

        imagen.EndInit();
        imagen.Freeze();
        return imagen;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

// Para enlazar en dos sentidos el opuesto de un bool (por ejemplo, "Contado" contra EsCredito).
public sealed class NegacionConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;
}

// Visible solo cuando no hay valor (por ejemplo, el ícono de "sin imagen").
public sealed class NuloAVisibleConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is null ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

// Visible solo cuando la cantidad es cero (mensajes de "no hay nada").
public sealed class CeroAVisibleConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is 0 ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class BoolAVisibilidadInversoConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
