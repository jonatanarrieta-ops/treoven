using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace Ledger.Desktop.Common;

// Muestra una foto de producto en grande, sin pasar de su tamaño real ni de la pantalla.
public partial class VentanaImagen
{
    private const double MargenPantalla = 0.85;
    private const double AltoBarras = 90;

    private VentanaImagen(BitmapSource imagen, string? titulo)
    {
        InitializeComponent();
        Foto.Source = imagen;
        Title = titulo ?? "Imagen";
        Barra.Title = Title;

        var area = SystemParameters.WorkArea;
        double escala = Math.Min(
            1,
            Math.Min(area.Width * MargenPantalla / imagen.PixelWidth, (area.Height * MargenPantalla - AltoBarras) / imagen.PixelHeight));
        Width = Math.Max(360, (imagen.PixelWidth * escala) + 24);
        Height = Math.Max(300, (imagen.PixelHeight * escala) + AltoBarras);

        Foto.MouseLeftButtonUp += (_, _) => Close();
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                Close();
            }
        };
    }

    public static void Mostrar(string? ruta, string? titulo)
    {
        if (ruta is null || !File.Exists(ruta))
        {
            return;
        }

        var imagen = new BitmapImage();
        imagen.BeginInit();
        imagen.UriSource = new Uri(ruta);
        imagen.CacheOption = BitmapCacheOption.OnLoad;
        imagen.EndInit();
        imagen.Freeze();

        var ventana = new VentanaImagen(imagen, titulo)
        {
            Owner = System.Windows.Application.Current.Windows.OfType<Window>().LastOrDefault(v => v.IsActive)
                    ?? System.Windows.Application.Current.MainWindow,
        };
        ventana.ShowDialog();
    }
}

// Se pone en cualquier foto: AmpliarImagen.Ruta="{Binding RutaImagen}". Con un clic se abre en grande.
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
