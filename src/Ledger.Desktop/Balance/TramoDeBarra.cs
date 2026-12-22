using System.Windows;
using System.Windows.Controls;

namespace Ledger.Desktop.Balance;

// Pone la barra en su tramo del ancho que haya. No pide ancho para ella: lo que manda es la pista.
public sealed class TramoDeBarra : Decorator
{
    // Un valor muy pequeño junto a uno enorme desaparecería.
    private const double AnchoMinimo = 2;

    public static readonly DependencyProperty InicioProperty = Registrar(nameof(Inicio));
    public static readonly DependencyProperty AnchoProperty = Registrar(nameof(Ancho));

    // De 0 a 1, como Ancho.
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
