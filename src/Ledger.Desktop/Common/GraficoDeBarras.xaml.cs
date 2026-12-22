using System.Windows;

namespace Ledger.Desktop.Common;

// Barras verticales ya medidas, repartidas en todo el ancho. Con valores, cada barra lleva escrito el suyo encima; si no,
// sale en un globo con el nombre completo.
public partial class GraficoDeBarras
{
    public static readonly DependencyProperty BarrasProperty = DependencyProperty.Register(
        nameof(Barras), typeof(IEnumerable<BarraVertical>), typeof(GraficoDeBarras));

    public static readonly DependencyProperty ConValoresProperty = DependencyProperty.Register(
        nameof(ConValores), typeof(bool), typeof(GraficoDeBarras));

    public static readonly DependencyProperty AltoDeBarrasProperty = DependencyProperty.Register(
        nameof(AltoDeBarras), typeof(double), typeof(GraficoDeBarras), new PropertyMetadata(140d));

    public static readonly DependencyProperty SeparacionProperty = DependencyProperty.Register(
        nameof(Separacion), typeof(Thickness), typeof(GraficoDeBarras), new PropertyMetadata(new Thickness(1, 0, 1, 0)));

    public GraficoDeBarras() => InitializeComponent();

    public IEnumerable<BarraVertical>? Barras
    {
        get => (IEnumerable<BarraVertical>?)GetValue(BarrasProperty);
        set => SetValue(BarrasProperty, value);
    }

    public bool ConValores
    {
        get => (bool)GetValue(ConValoresProperty);
        set => SetValue(ConValoresProperty, value);
    }

    // El alto reservado: el de la barra más alta que se vaya a entregar.
    public double AltoDeBarras
    {
        get => (double)GetValue(AltoDeBarrasProperty);
        set => SetValue(AltoDeBarrasProperty, value);
    }

    public Thickness Separacion
    {
        get => (Thickness)GetValue(SeparacionProperty);
        set => SetValue(SeparacionProperty, value);
    }
}
