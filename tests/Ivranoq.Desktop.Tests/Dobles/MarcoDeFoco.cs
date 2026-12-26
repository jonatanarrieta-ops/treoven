using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using static Ivranoq.Desktop.Tests.Dobles.ArbolVisual;

namespace Ivranoq.Desktop.Tests.Dobles;

// Se arma como lo hace WPF: el de verdad solo aparece si lo último que se usó fue un teclado real.
internal static class MarcoDeFoco
{
    public static Rect De(FrameworkElement control, UIElement dentroDe)
    {
        var marco = new Control { Style = control.FocusVisualStyle.ShouldNotBeNull() };
        marco.Measure(control.RenderSize);
        marco.Arrange(new Rect(control.RenderSize));
        var dibujo = Descendientes<Shape>(marco).ShouldHaveSingleItem();
        var enElControl = dibujo.TransformToAncestor(marco).TransformBounds(new Rect(dibujo.RenderSize));
        return control.TransformToVisual(dentroDe).TransformBounds(enElControl);
    }

    public static void EstaCompleto(FrameworkElement control, UIElement dentroDe)
    {
        const double Aire = 1;
        var (marco, zona) = (De(control, dentroDe), ZonaVisible(control, dentroDe));
        zona.Inflate(-Aire, -Aire);
        zona.Contains(marco).ShouldBeTrue($"El marco {marco} se sale de {zona}.");
    }

    // WPF recorta ahí también el marco.
    private static Rect ZonaVisible(DependencyObject control, UIElement dentroDe)
    {
        while (control is not ScrollContentPresenter)
        {
            control = VisualTreeHelper.GetParent(control).ShouldNotBeNull();
        }

        var zona = (ScrollContentPresenter)control;
        return zona.TransformToVisual(dentroDe).TransformBounds(new Rect(zona.RenderSize));
    }
}
