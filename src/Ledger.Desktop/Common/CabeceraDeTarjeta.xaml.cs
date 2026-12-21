using System.Windows;
using Wpf.Ui.Controls;

namespace Ledger.Desktop.Common;

// Ícono pequeño de color y etiqueta, para encabezar tarjetas con varias filas (Balance).
public partial class CabeceraDeTarjeta
{
    public static readonly DependencyProperty TextoProperty = DependencyProperty.Register(
        nameof(Texto), typeof(string), typeof(CabeceraDeTarjeta), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty IconoProperty = DependencyProperty.Register(
        nameof(Icono), typeof(SymbolRegular), typeof(CabeceraDeTarjeta), new PropertyMetadata(SymbolRegular.Info24));

    public static readonly DependencyProperty TonoProperty = DependencyProperty.Register(
        nameof(Tono), typeof(Tono), typeof(CabeceraDeTarjeta), new PropertyMetadata(Tono.Marca, AlCambiarTono));

    public static readonly DependencyProperty EsTituloProperty = DependencyProperty.Register(
        nameof(EsTitulo), typeof(bool), typeof(CabeceraDeTarjeta), new PropertyMetadata(false, AlCambiarEsTitulo));

    public CabeceraDeTarjeta()
    {
        InitializeComponent();
        Tonos.Pintar(this, FondoIcono, SimboloIcono, Tono);
    }

    public string Texto
    {
        get => (string)GetValue(TextoProperty);
        set => SetValue(TextoProperty, value);
    }

    public SymbolRegular Icono
    {
        get => (SymbolRegular)GetValue(IconoProperty);
        set => SetValue(IconoProperty, value);
    }

    // Título de una sección (Configuración) en lugar de la etiqueta pequeña de un indicador (Balance).
    public bool EsTitulo
    {
        get => (bool)GetValue(EsTituloProperty);
        set => SetValue(EsTituloProperty, value);
    }

    public Tono Tono
    {
        get => (Tono)GetValue(TonoProperty);
        set => SetValue(TonoProperty, value);
    }

    private static void AlCambiarEsTitulo(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var cabecera = (CabeceraDeTarjeta)d;
        cabecera.TextoCabecera.Style = (Style)cabecera.FindResource((bool)e.NewValue ? "TituloDeTarjeta" : "Etiqueta");
    }

    private static void AlCambiarTono(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var cabecera = (CabeceraDeTarjeta)d;
        Tonos.Pintar(cabecera, cabecera.FondoIcono, cabecera.SimboloIcono, (Tono)e.NewValue);
    }
}
