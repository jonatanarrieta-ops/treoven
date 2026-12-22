using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Ledger.Desktop.Balance;
using Ledger.Desktop.Tests.Dobles;

namespace Ledger.Desktop.Tests.Balance;

[Collection(nameof(AplicacionDePrueba))]
public sealed class DibujosDelBalanceTests(AplicacionDePrueba aplicacion)
{
    [Theory]
    [InlineData(0)]
    [InlineData(17)]
    [InlineData(100)]
    public void CienPuntos_PintaTantosComoPesos(int pesos) => aplicacion.Ejecutar(() =>
    {
        var dibujo = new CienPuntos { Pesos = pesos, Brocha = Brushes.Red, BrochaVacios = Brushes.Blue };
        dibujo.Measure(new Size(257, double.PositiveInfinity));
        dibujo.DesiredSize.ShouldBe(new Size(257, 62));
        dibujo.Arrange(new Rect(dibujo.DesiredSize));

        var colores = Centros(dibujo).ToList();
        colores.Count(c => c == Colors.Red).ShouldBe(pesos);
        colores.Count(c => c == Colors.Blue).ShouldBe(100 - pesos);
        colores.Take(pesos).ShouldAllBe(c => c == Colors.Red);
    });

    [Theory]
    [InlineData(0.25, 0.5, 50, 100)]
    [InlineData(0, 0, 0, 0)]
    [InlineData(0, 1, 0, 200)]
    [InlineData(0.5, 0.00001, 100, 2)]
    [InlineData(1, 0.00001, 198, 2)]
    public void TramoDeBarra_PoneLaBarraEnSuTramoSinSalirse(double inicio, double ancho, double x, double largo) => aplicacion.Ejecutar(() =>
    {
        var barra = new Border { Height = 20 };
        var tramo = new TramoDeBarra { Inicio = inicio, Ancho = ancho, Child = barra };
        tramo.Measure(new Size(200, 100));
        tramo.DesiredSize.ShouldBe(new Size(0, 20));
        tramo.Arrange(new Rect(0, 0, 200, 20));

        (barra.TranslatePoint(default, tramo).X, barra.ActualWidth).ShouldBe((x, largo));
    });

    // El color del centro de cada punto, fila por fila.
    private static IEnumerable<Color> Centros(CienPuntos dibujo)
    {
        var imagen = new RenderTargetBitmap(257, 62, 96, 96, PixelFormats.Pbgra32);
        imagen.Render(dibujo);
        for (int i = 0; i < CienPuntos.PorFila * CienPuntos.Filas; i++)
        {
            byte[] punto = new byte[4];
            imagen.CopyPixels(new Int32Rect(5 + (i % CienPuntos.PorFila * 13), 5 + (i / CienPuntos.PorFila * 13), 1, 1), punto, 4, 0);
            yield return Color.FromArgb(punto[3], punto[2], punto[1], punto[0]);
        }
    }
}
