using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Ledger.Desktop.Common;

// La foto de un producto o, si no tiene o no se puede leer, sus iniciales sobre un tono fijo.
public partial class FotoDeProducto
{
    public static readonly DependencyProperty RutaProperty = DependencyProperty.Register(
        nameof(Ruta), typeof(string), typeof(FotoDeProducto), new PropertyMetadata(null, AlCambiarFoto));

    public static readonly DependencyProperty NombreProperty = DependencyProperty.Register(
        nameof(Nombre), typeof(string), typeof(FotoDeProducto), new PropertyMetadata(string.Empty, AlCambiarNombre));

    public static readonly DependencyProperty EsquinasProperty = DependencyProperty.Register(
        nameof(Esquinas), typeof(CornerRadius), typeof(FotoDeProducto), new PropertyMetadata(new CornerRadius(8)));

    public static readonly DependencyProperty AnchoDePixelesProperty = DependencyProperty.Register(
        nameof(AnchoDePixeles), typeof(int), typeof(FotoDeProducto), new PropertyMetadata(120, AlCambiarFoto));

    public FotoDeProducto()
    {
        InitializeComponent();
        MostrarNombre();
    }

    public string? Ruta
    {
        get => (string?)GetValue(RutaProperty);
        set => SetValue(RutaProperty, value);
    }

    public string Nombre
    {
        get => (string)GetValue(NombreProperty);
        set => SetValue(NombreProperty, value);
    }

    public CornerRadius Esquinas
    {
        get => (CornerRadius)GetValue(EsquinasProperty);
        set => SetValue(EsquinasProperty, value);
    }

    public int AnchoDePixeles
    {
        get => (int)GetValue(AnchoDePixelesProperty);
        set => SetValue(AnchoDePixelesProperty, value);
    }

    private static void AlCambiarFoto(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((FotoDeProducto)d).MostrarFoto();

    private static void AlCambiarNombre(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((FotoDeProducto)d).MostrarNombre();

    private void MostrarNombre()
    {
        string nombre = Nombre ?? string.Empty;
        ((TextBlock)Iniciales.Child).Text = Ledger.Domain.Configuracion.Iniciales.De(nombre);
        Iniciales.SetResourceReference(Border.BackgroundProperty, TonoDeFoto.Recurso(nombre));
    }

    private void MostrarFoto()
    {
        var foto = ImagenDesdeArchivoConverter.Cargar(Ruta, AnchoDePixeles);
        Imagen.Background = foto is null ? null : new ImageBrush(foto) { Stretch = Stretch.UniformToFill };
        Iniciales.Visibility = foto is null ? Visibility.Visible : Visibility.Collapsed;
    }
}
