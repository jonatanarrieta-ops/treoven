using System.Windows;
using System.Windows.Controls;

namespace Ledger.Desktop.Common;

// Cuadros con una cifra cada uno, que llenan el ancho en columnas iguales. Si una cifra no cabe en su columna, el ancho se
// reparte según lo que pide cada una; si ni así caben, van de a dos por línea.
public sealed class FilaDeCifras : Panel
{
    private const double Espacio = 8;

    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (UIElement cuadro in InternalChildren)
        {
            cuadro.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        }

        var lineas = Repartir(availableSize.Width);

        // Con el ancho que le toca, para que lo que no quepa salga con puntos suspensivos.
        foreach (var (cuadro, ancho) in lineas.SelectMany(l => l).Where(c => c.Cuadro.DesiredSize.Width > c.Ancho))
        {
            cuadro.Measure(new Size(ancho, double.PositiveInfinity));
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

    private List<List<(UIElement Cuadro, double Ancho)>> Repartir(double ancho)
    {
        var cuadros = InternalChildren.Cast<UIElement>().ToList();
        int porLinea = cuadros.Sum(c => c.DesiredSize.Width) <= Libre(ancho, cuadros.Count) ? cuadros.Count : 2;
        return [.. cuadros.Chunk(porLinea).Select(linea => EnLinea(linea, Libre(ancho, linea.Length)))];
    }

    private static List<(UIElement Cuadro, double Ancho)> EnLinea(UIElement[] linea, double libre)
    {
        double igual = libre / linea.Length;
        double sobra = libre - linea.Sum(c => c.DesiredSize.Width);
        bool iguales = sobra < 0 || linea.All(c => c.DesiredSize.Width <= igual);
        return [.. linea.Select(c => (c, iguales ? igual : c.DesiredSize.Width + (sobra / linea.Length)))];
    }

    private static double Libre(double ancho, int cuadros) => Math.Max(0, ancho - (Espacio * (cuadros - 1)));

    private static double Ancho(List<(UIElement Cuadro, double Ancho)> linea) =>
        linea.Sum(c => c.Ancho) + (Espacio * (linea.Count - 1));

    private static double Alto(List<(UIElement Cuadro, double Ancho)> linea) => linea.Max(c => c.Cuadro.DesiredSize.Height);
}
