using System.Windows;
using System.Windows.Controls;

namespace Treoven.Desktop.Balance;

// No pide ancho, porque el tramo se calcula sobre el que le den.
public sealed class TramoDeBarra : Decorator
{
    // Un valor muy pequeño desaparecería junto a uno enorme.
    private const double AnchoMinimo = 2;

    public static readonly DependencyProperty InicioProperty = Registrar(nameof(Inicio));
    public static readonly DependencyProperty AnchoProperty = Registrar(nameof(Ancho));

    public double Inicio
    {
        get => (double)GetValue(InicioProperty);
        set => SetValue(InicioProperty, value);
    }

    public double Ancho
    {
        get => (double)GetValue(AnchoProperty);
        set => SetValue(AnchoProperty, value);
    }

    protected override Size MeasureOverride(Size constraint)
    {
        Child?.Measure(constraint);
        return new Size(0, Child?.DesiredSize.Height ?? 0);
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        double total = arrangeSize.Width;
        double ancho = Ancho <= 0 ? 0 : Math.Min(total, Math.Max(AnchoMinimo, Ancho * total));
        Child?.Arrange(new Rect(Math.Min(Inicio * total, total - ancho), 0, ancho, arrangeSize.Height));
        return arrangeSize;
    }

    private static DependencyProperty Registrar(string nombre) => DependencyProperty.Register(
        nombre, typeof(double), typeof(TramoDeBarra), new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsArrange));
}
