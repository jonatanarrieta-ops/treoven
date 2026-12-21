using System.Windows;
using Wpf.Ui.Controls;

namespace Ledger.Desktop.Common;

public partial class EncabezadoDePagina
{
    public static readonly DependencyProperty TituloProperty = DependencyProperty.Register(
        nameof(Titulo), typeof(string), typeof(EncabezadoDePagina), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty SubtituloProperty = DependencyProperty.Register(
        nameof(Subtitulo), typeof(string), typeof(EncabezadoDePagina), new PropertyMetadata(null, AlCambiarSubtitulo));

    public static readonly DependencyProperty IconoProperty = DependencyProperty.Register(
        nameof(Icono), typeof(SymbolRegular), typeof(EncabezadoDePagina), new PropertyMetadata(SymbolRegular.Home24));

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

    public SymbolRegular Icono
    {
        get => (SymbolRegular)GetValue(IconoProperty);
        set => SetValue(IconoProperty, value);
    }

    private static void AlCambiarSubtitulo(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((EncabezadoDePagina)d).TextoSubtitulo.Visibility =
            string.IsNullOrEmpty(e.NewValue as string) ? Visibility.Collapsed : Visibility.Visible;
}
