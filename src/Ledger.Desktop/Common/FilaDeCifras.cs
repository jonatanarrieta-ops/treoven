using System.Windows;
using System.Windows.Controls;

namespace Ledger.Desktop.Common;

// Cuadros con una cifra cada uno, que llenan el ancho en columnas iguales. Si una cifra no cabe en su columna, el ancho se
// reparte según lo que pide cada una; si ni así caben, van de a dos por línea.
public sealed class FilaDeCifras : Panel
{
    private const double Espacio = 8;

    // Lo que pide cada cuadro sin límite de ancho, y cuántos van por línea. Se deciden al medir y sirven también al
    // acomodar: el cuadro que no cupo se mide de nuevo, pide menos y daría otro reparto.
    private double[] _pedidos = [];
    private int _porLinea = 1;

    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (UIElement cuadro in InternalChildren)
        {
            cuadro.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        }

        _pedidos = [.. InternalChildren.Cast<UIElement>().Select(c => c.DesiredSize.Width)];
        if (_pedidos.Length == 0)
        {
            return default;
        }

        double ancho = double.IsInfinity(availableSize.Width) ? EnUnaLineaDeIguales() : availableSize.Width;
        _porLinea = _pedidos.Sum() <= Libre(ancho, _pedidos.Length) ? _pedidos.Length : 2;
        var lineas = Repartir(ancho);

        // Con el ancho que le toca, para que lo que no quepa salga con puntos suspensivos.
        foreach (var (cuadro, suAncho) in lineas.SelectMany(l => l).Where(c => c.Cuadro.DesiredSize.Width > c.Ancho))
        {
            cuadro.Measure(new Size(suAncho, double.PositiveInfinity));
        }

        return new Size(lineas.Max(Ancho), lineas.Sum(Alto) + (Espacio * (lineas.Count - 1)));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        double y = 0;
        foreach (var linea in Repartir(finalSize.Width))
        {
            double x = 0;
            foreach (var (cuadro, ancho) in linea)
            {
                cuadro.Arrange(new Rect(x, y, ancho, Alto(linea)));
                x += ancho + Espacio;
            }

            y += Alto(linea) + Espacio;
        }

        return finalSize;
    }

    private double EnUnaLineaDeIguales() => (_pedidos.Max() * _pedidos.Length) + (Espacio * (_pedidos.Length - 1));

    private List<List<(UIElement Cuadro, double Ancho)>> Repartir(double ancho) =>
        [.. InternalChildren.Cast<UIElement>().Zip(_pedidos).Chunk(_porLinea).Select(l => EnLinea(l, Libre(ancho, l.Length)))];

    private static List<(UIElement Cuadro, double Ancho)> EnLinea((UIElement Cuadro, double Pedido)[] linea, double libre)
    {
        double igual = libre / linea.Length;
        double sobra = libre - linea.Sum(c => c.Pedido);
        bool iguales = sobra < 0 || linea.All(c => c.Pedido <= igual);
        return [.. linea.Select(c => (c.Cuadro, iguales ? igual : c.Pedido + (sobra / linea.Length)))];
    }

    private static double Libre(double ancho, int cuadros) => Math.Max(0, ancho - (Espacio * (cuadros - 1)));

    private static double Ancho(List<(UIElement Cuadro, double Ancho)> linea) =>
        linea.Sum(c => c.Ancho) + (Espacio * (linea.Count - 1));

    private static double Alto(List<(UIElement Cuadro, double Ancho)> linea) => linea.Max(c => c.Cuadro.DesiredSize.Height);
}
