using System.Windows;

namespace Ledger.Desktop.Common;

public partial class EncabezadoDePagina
{
    public static readonly DependencyProperty TituloProperty = DependencyProperty.Register(
        nameof(Titulo), typeof(string), typeof(EncabezadoDePagina), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty SubtituloProperty = DependencyProperty.Register(
        nameof(Subtitulo), typeof(string), typeof(EncabezadoDePagina), new PropertyMetadata(null, AlCambiarSubtitulo));

    public static readonly DependencyProperty AccionesProperty = DependencyProperty.Register(
        nameof(Acciones), typeof(object), typeof(EncabezadoDePagina));

    public EncabezadoDePagina() => InitializeComponent();

    public string Titulo
    {
        get => (string)GetValue(TituloProperty);
        set => SetValue(TituloProperty, value);
    }

    public string? Subtitulo
    {
        get => (string?)GetValue(SubtituloProperty);
        set => SetValue(SubtituloProperty, value);
    }

    // Los botones de la página, a la derecha: el título y el subtítulo se recortan antes de quedar debajo.
    public object? Acciones
    {
        get => GetValue(AccionesProperty);
        set => SetValue(AccionesProperty, value);
    }

    private static void AlCambiarSubtitulo(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((EncabezadoDePagina)d).TextoSubtitulo.Visibility =
            string.IsNullOrEmpty(e.NewValue as string) ? Visibility.Collapsed : Visibility.Visible;
}
