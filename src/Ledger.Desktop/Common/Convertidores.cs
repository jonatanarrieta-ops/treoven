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
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Cargar(
            value as string,
            int.TryParse(parameter as string, NumberStyles.Integer, CultureInfo.InvariantCulture, out int ancho) ? ancho : 0);

    // Sin archivo o con uno dañado no hay imagen: la pantalla muestra lo que tenga para ese caso. Con ancho 0 se lee a
    // su tamaño.
    public static BitmapImage? Cargar(string? ruta, int anchoDePixeles)
    {
        if (ruta is null || !File.Exists(ruta))
        {
            return null;
        }

        try
        {
            var imagen = new BitmapImage();
            imagen.BeginInit();
            imagen.UriSource = new Uri(ruta);
            imagen.CacheOption = BitmapCacheOption.OnLoad;
            imagen.DecodePixelWidth = anchoDePixeles;
            imagen.EndInit();
            imagen.Freeze();
            return imagen;
        }
        catch (Exception ex) when (ex is NotSupportedException or FileFormatException or IOException
                                       or UnauthorizedAccessException)
        {
            return null;
        }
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

// Para marcar, entre varios elementos, el que está elegido: compara el elemento con el elegido.
public sealed class SonIgualesConverter : IMultiValueConverter
{
    public object Convert(object?[] values, Type targetType, object? parameter, CultureInfo culture) =>
        values is [{ } uno, { } otro] && uno.Equals(otro);

    public object[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
