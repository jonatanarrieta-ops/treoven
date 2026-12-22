using System.Windows;
using System.Windows.Controls;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;

namespace Ledger.Desktop.Tests.Dobles;

internal static class TextosDibujados
{
    // Lo que WPF redondea al ubicar un texto que sí cabe.
    private const double Holgura = 0.5;

    // Se ven enteros: sin puntos suspensivos y sin salirse de donde están.
    public static void EstanCompletos(FrameworkElement dentroDe, params string[] esperados)
    {
        foreach (string esperado in esperados)
        {
            EstaCompleto(dentroDe, Descendientes<TextBlock>(dentroDe).Where(t => t.IsVisible && t.Text == esperado)
                .ShouldHaveSingleItem($"No se ve \"{esperado}\"."));
        }
    }

    // El que puede ocupar varios renglones: con el ancho que tiene, no le falta alto.
    public static void SeLeeEntero(FrameworkElement dentroDe, TextBlock texto)
    {
        var copia = new TextBlock
        {
            Text = texto.Text, FontFamily = texto.FontFamily, FontSize = texto.FontSize, FontWeight = texto.FontWeight,
            TextWrapping = TextWrapping.Wrap,
        };
        copia.Measure(new Size(texto.ActualWidth + Holgura, double.PositiveInfinity));
        texto.ActualHeight.ShouldBeGreaterThanOrEqualTo(copia.DesiredSize.Height - Holgura, texto.Text);
        texto.TranslatePoint(new Point(texto.ActualWidth, 0), dentroDe).X.ShouldBeLessThanOrEqualTo(dentroDe.ActualWidth + Holgura, texto.Text);
    }

    public static void EstaCompleto(FrameworkElement dentroDe, TextBlock texto)
    {
        var copia = new TextBlock
        {
            Text = texto.Text, FontFamily = texto.FontFamily, FontSize = texto.FontSize, FontWeight = texto.FontWeight,
        };
        copia.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        texto.ActualWidth.ShouldBeGreaterThanOrEqualTo(copia.DesiredSize.Width - Holgura, texto.Text);
        texto.TranslatePoint(new Point(texto.ActualWidth, 0), dentroDe).X.ShouldBeLessThanOrEqualTo(dentroDe.ActualWidth + Holgura, texto.Text);
    }
}
