using System.Windows;
using System.Windows.Controls;

namespace Ledger.Desktop.Common;

// Apoya la barra abajo y le da su parte del alto que haya. No pide alto para ella: si lo pidiera, un gráfico que creció
// con la ventana ya no volvería a encogerse.
public sealed class AreaDeBarra : Decorator
{
    public static readonly DependencyProperty ParteProperty = DependencyProperty.Register(
        nameof(Parte), typeof(double), typeof(AreaDeBarra),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsArrange));

    public static readonly DependencyProperty AltoMinimoProperty = DependencyProperty.Register(
        nameof(AltoMinimo), typeof(double), typeof(AreaDeBarra),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsArrange));

    public double Parte
    {
        get => (double)GetValue(ParteProperty);
        set => SetValue(ParteProperty, value);
    }

    public double AltoMinimo
    {
        get => (double)GetValue(AltoMinimoProperty);
        set => SetValue(AltoMinimoProperty, value);
    }

    protected override Size MeasureOverride(Size constraint)
    {
        Child?.Measure(constraint);
        return new Size(Child?.DesiredSize.Width ?? 0, 0);
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        double alto = Math.Min(arrangeSize.Height, Math.Max(AltoMinimo, Parte * arrangeSize.Height));
        Child?.Arrange(new Rect(0, arrangeSize.Height - alto, arrangeSize.Width, alto));
        return arrangeSize;
    }
}
