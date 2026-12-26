using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace Ivranoq.Desktop.Common;

public partial class VentanaImagen
{
    private const double MargenPantalla = 0.85;
    private const double AltoBarras = 90;
    private const double AnchoMinimo = 360;
    private const double AltoMinimo = 300;

    private VentanaImagen(BitmapSource? imagen, string? titulo)
    {
        InitializeComponent();
        Foto.Source = imagen;
        Title = titulo ?? "Imagen";
        Barra.Title = Title;

        if (imagen is null)
        {
            Foto.Visibility = Visibility.Collapsed;
            NoSeLee.Visibility = Visibility.Visible;
            ComoCerrar.Text = "Esc para cerrar";
            (Width, Height) = (AnchoMinimo, AltoMinimo);
        }
        else
        {
            AjustarA(imagen);
        }

        Foto.MouseLeftButtonUp += (_, _) => Close();
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                Close();
            }
        };
    }

    private void AjustarA(BitmapSource imagen)
    {
        var area = SystemParameters.WorkArea;
        double escala = Math.Min(
            1,
            Math.Min(area.Width * MargenPantalla / imagen.PixelWidth, (area.Height * MargenPantalla - AltoBarras) / imagen.PixelHeight));
        Width = Math.Max(AnchoMinimo, (imagen.PixelWidth * escala) + 24);
        Height = Math.Max(AltoMinimo, (imagen.PixelHeight * escala) + AltoBarras);
    }

    public static void Mostrar(string? ruta, string? titulo)
    {
        if (ruta is null || !File.Exists(ruta))
        {
            return;
        }

        var ventana = Crear(ruta, titulo);
        ventana.Owner = System.Windows.Application.Current.Windows.OfType<Window>().LastOrDefault(v => v.IsActive)
            ?? System.Windows.Application.Current.MainWindow;
        ventana.ShowDialog();
    }

    public static VentanaImagen Crear(string ruta, string? titulo) => new(LectorDeImagenes.Leer(ruta), titulo);
}

public static class AmpliarImagen
{
    public static readonly DependencyProperty RutaProperty = DependencyProperty.RegisterAttached(
        "Ruta", typeof(string), typeof(AmpliarImagen), new PropertyMetadata(null, AlCambiarRuta));

    public static readonly DependencyProperty TituloProperty = DependencyProperty.RegisterAttached(
        "Titulo", typeof(string), typeof(AmpliarImagen), new PropertyMetadata(null));

    public static string? GetRuta(DependencyObject elemento) => (string?)elemento?.GetValue(RutaProperty);

    public static void SetRuta(DependencyObject elemento, string? valor) => elemento?.SetValue(RutaProperty, valor);

    public static string? GetTitulo(DependencyObject elemento) => (string?)elemento?.GetValue(TituloProperty);

    public static void SetTitulo(DependencyObject elemento, string? valor) => elemento?.SetValue(TituloProperty, valor);

    private static void AlCambiarRuta(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement elemento)
        {
            return;
        }

        elemento.MouseLeftButtonUp -= AlHacerClic;
        bool hayImagen = e.NewValue is string;
        elemento.Cursor = hayImagen ? Cursors.Hand : null;
        elemento.ToolTip = hayImagen ? "Ver imagen en grande" : null;
        if (hayImagen)
        {
            elemento.MouseLeftButtonUp += AlHacerClic;
        }
    }

    private static void AlHacerClic(object sender, MouseButtonEventArgs e)
    {
        var elemento = (FrameworkElement)sender;
        e.Handled = true;
        VentanaImagen.Mostrar(GetRuta(elemento), GetTitulo(elemento));
    }
}
