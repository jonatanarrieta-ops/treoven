using System.Windows;
using System.Windows.Controls;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;

namespace Ledger.Desktop.Tests.Dobles;

internal static class TextosDibujados
{
    // Se ven enteros: sin puntos suspensivos y sin salirse de donde están.
    public static void EstanCompletos(FrameworkElement dentroDe, params string[] esperados)
    {
        foreach (string esperado in esperados)
        {
            var texto = Descendientes<TextBlock>(dentroDe).Where(t => t.IsVisible && t.Text == esperado)
                .ShouldHaveSingleItem($"No se ve \"{esperado}\".");
            var copia = new TextBlock
            {
                Text = esperado, FontFamily = texto.FontFamily, FontSize = texto.FontSize, FontWeight = texto.FontWeight,
            };
            copia.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            texto.ActualWidth.ShouldBeGreaterThanOrEqualTo(copia.DesiredSize.Width - 0.5, esperado);
            texto.TranslatePoint(new Point(texto.ActualWidth, 0), dentroDe).X.ShouldBeLessThanOrEqualTo(dentroDe.ActualWidth, esperado);
        }
    }
}
