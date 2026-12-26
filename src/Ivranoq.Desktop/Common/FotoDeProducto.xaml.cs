using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Ivranoq.Desktop.Common;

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

    private bool _armandose;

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

    public override void BeginInit()
    {
        _armandose = true;
        base.BeginInit();
    }

    // En una plantilla, el ancho llega después de la ruta: leer antes de tener los dos sería leer dos veces.
    public override void EndInit()
    {
        base.EndInit();
        _armandose = false;
        MostrarFoto();
    }

    private static void AlCambiarFoto(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((FotoDeProducto)d).MostrarFoto();

    private static void AlCambiarNombre(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((FotoDeProducto)d).MostrarNombre();

    private void MostrarNombre()
    {
        string nombre = Nombre ?? string.Empty;
        ((TextBlock)Iniciales.Child).Text = Ivranoq.Domain.Configuracion.Iniciales.De(nombre);
        Iniciales.SetResourceReference(Border.BackgroundProperty, TonoDeFoto.Recurso(nombre));
    }

    private void MostrarFoto()
    {
        if (_armandose)
        {
            return;
        }

        var foto = LectorDeImagenes.Leer(Ruta, AnchoDePixeles);
        Imagen.Background = foto is null ? null : new ImageBrush(foto) { Stretch = Stretch.UniformToFill };
        Iniciales.Visibility = foto is null ? Visibility.Visible : Visibility.Collapsed;
    }
}
