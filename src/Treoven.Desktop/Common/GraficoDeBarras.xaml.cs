using System.Windows;
using System.Windows.Input;

namespace Treoven.Desktop.Common;

public partial class GraficoDeBarras
{
    public static readonly DependencyProperty BarrasProperty = DependencyProperty.Register(
        nameof(Barras), typeof(IEnumerable<BarraVertical>), typeof(GraficoDeBarras));

    public static readonly DependencyProperty AltoMinimoDeBarrasProperty = DependencyProperty.Register(
        nameof(AltoMinimoDeBarras), typeof(double), typeof(GraficoDeBarras), new PropertyMetadata(140d));

    public static readonly DependencyProperty SeparacionProperty = DependencyProperty.Register(
        nameof(Separacion), typeof(Thickness), typeof(GraficoDeBarras), new PropertyMetadata(new Thickness(1, 0, 1, 0)));

    public GraficoDeBarras() => InitializeComponent();

    public IEnumerable<BarraVertical>? Barras
    {
        get => (IEnumerable<BarraVertical>?)GetValue(BarrasProperty);
        set => SetValue(BarrasProperty, value);
    }

    public double AltoMinimoDeBarras
    {
        get => (double)GetValue(AltoMinimoDeBarrasProperty);
        set => SetValue(AltoMinimoDeBarrasProperty, value);
    }

    public Thickness Separacion
    {
        get => (Thickness)GetValue(SeparacionProperty);
        set => SetValue(SeparacionProperty, value);
    }

    // Las flechas se atienden aquí porque la barra de desplazamiento de la página se queda con ellas antes que la
    // navegación de WPF.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        FocusNavigationDirection? hacia = e.Key switch
        {
            Key.Left => FocusNavigationDirection.Left,
            Key.Right => FocusNavigationDirection.Right,
            _ => null,
        };
        if (!e.Handled && hacia is { } direccion && e.OriginalSource is UIElement barra)
        {
            barra.MoveFocus(new TraversalRequest(direccion));
            e.Handled = true;
        }
    }
}
