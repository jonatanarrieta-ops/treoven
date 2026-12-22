using System.Windows;
using Wpf.Ui.Controls;

namespace Ledger.Desktop.Common;

// Ícono pequeño de color y título, para encabezar cada sección de Ajustes.
public partial class CabeceraDeTarjeta
{
    public static readonly DependencyProperty TextoProperty = DependencyProperty.Register(
        nameof(Texto), typeof(string), typeof(CabeceraDeTarjeta), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty IconoProperty = DependencyProperty.Register(
        nameof(Icono), typeof(SymbolRegular), typeof(CabeceraDeTarjeta), new PropertyMetadata(SymbolRegular.Info24));

    public static readonly DependencyProperty TonoProperty = DependencyProperty.Register(
        nameof(Tono), typeof(Tono), typeof(CabeceraDeTarjeta), new PropertyMetadata(Tono.Marca, AlCambiarTono));

    public CabeceraDeTarjeta()
    {
        InitializeComponent();
        Tonos.Pintar(FondoIcono, SimboloIcono, Tono);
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

    public Tono Tono
    {
        get => (Tono)GetValue(TonoProperty);
        set => SetValue(TonoProperty, value);
    }

    private static void AlCambiarTono(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var cabecera = (CabeceraDeTarjeta)d;
        Tonos.Pintar(cabecera.FondoIcono, cabecera.SimboloIcono, (Tono)e.NewValue);
    }
}
