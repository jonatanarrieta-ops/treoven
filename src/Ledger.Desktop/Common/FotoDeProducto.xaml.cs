using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Ledger.Desktop.Common;

public partial class FotoDeProducto
{
    public static readonly DependencyProperty RutaProperty = DependencyProperty.Register(
        nameof(Ruta), typeof(string), typeof(FotoDeProducto), new PropertyMetadata(null, AlCambiarFoto));

    public static readonly DependencyProperty NombreProperty = DependencyProperty.Register(
        nameof(Nombre), typeof(string), typeof(FotoDeProducto), new PropertyMetadata(string.Empty, AlCambiarNombre));

    public static readonly DependencyProperty EsquinasProperty = DependencyProperty.Register(
        nameof(Esquinas), typeof(CornerRadius), typeof(FotoDeProducto), new PropertyMetadata(new CornerRadius(8)));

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

    // Si fuera de dependencia, en una plantilla llegaría después de la ruta y cada foto se leería dos veces.
    public int AnchoDePixeles { get; set; } = 120;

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
        var foto = LectorDeImagenes.Leer(Ruta, AnchoDePixeles);
        Imagen.Background = foto is null ? null : new ImageBrush(foto) { Stretch = Stretch.UniformToFill };
        Iniciales.Visibility = foto is null ? Visibility.Visible : Visibility.Collapsed;
    }
}
