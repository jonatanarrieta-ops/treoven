using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;

namespace Ledger.Desktop.Tests.Dobles;

// El marco que se dibuja alrededor del control al llegar con el teclado. Se arma como lo hace WPF, con el estilo de foco y el
// tamaño del control: el de verdad solo aparece si lo último que se usó fue un teclado real.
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

    // Entero y sin pegarse a donde se recorta.
    public static void EstaCompleto(FrameworkElement control, UIElement dentroDe)
    {
        const double Aire = 1;
        var (marco, zona) = (De(control, dentroDe), ZonaVisible(control, dentroDe));
        zona.Inflate(-Aire, -Aire);
        zona.Contains(marco).ShouldBeTrue($"El marco {marco} se sale de {zona}.");
    }

    // Lo que deja ver la zona que se desliza: WPF recorta ahí también el marco.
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
