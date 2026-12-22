using System.Globalization;
using System.Windows;
using System.Windows.Media;
using Ledger.Desktop.Inventario;
using Ledger.Desktop.Tema;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Tests.Tema;

namespace Ledger.Desktop.Tests.Inventario;

[Collection(nameof(AplicacionDePrueba))]
public sealed class GraficoDeExistenciasTests(AplicacionDePrueba aplicacion)
{
    private static readonly DateTime Hoy = new(2026, 12, 22, 16, 30, 0);

    [Theory]
    [InlineData(new[] { 15, 28, 26 }, 6, "De 15 a 26 unidades; mínimo 6")]
    [InlineData(new[] { 0, 1_250 }, null, "De 0 a 1.250 unidades")]
    [InlineData(new[] { 3, 1 }, 0, "De 3 a 1 unidad")]
    [InlineData(new[] { 15 }, 6, "")]
    public void Lectura_DiceDeCuantasACuantas(int[] unidades, int? minimo, string esperado) =>
        aplicacion.Ejecutar(() => Grafico(unidades, minimo).Lectura.ShouldBe(esperado));

    [Theory]
    [InlineData(28, 30)]
    [InlineData(1, 2)]
    [InlineData(0, 2)]
    [InlineData(30, 30)]
    [InlineData(31, 40)]
    [InlineData(9, 10)]
    [InlineData(1_250, 1_500)]
    public void Tope_EsUnNumeroRedondoConMitadEntera(int maximo, int esperado) =>
        GraficoDeExistencias.TopeDe(maximo).ShouldBe(esperado);

    [Fact]
    public void Dibujo_LlevaLaEscalaLasFechasYElMinimo() => ConElDibujo(() => Grafico([15, 28, 26], 6), (dibujo, _) =>
        Textos(dibujo).ShouldBe(["0", "15", "30", "Mínimo 6", "20 nov.", "1 dic.", "11 dic.", "hoy"], ignoreOrder: true));

    [Fact]
    public void Dibujo_SinMinimo_NoLlevaSuLinea() => ConElDibujo(() => Grafico([15, 28, 26], null), (dibujo, _) =>
        Textos(dibujo).ShouldNotContain(t => t.StartsWith("Mínimo")));

    // Con un mínimo por encima de todo lo que hubo, su línea también tiene que caber.
    [Theory]
    [InlineData(new[] { 15, 28, 26 }, 6)]
    [InlineData(new[] { 3, 0, 1 }, 1_250)]
    [InlineData(new[] { 12_500, 0 }, 1)]
    [InlineData(new[] { 0, 0 }, null)]
    public void Dibujo_NoSeSaleDeSuSitio(int[] unidades, int? minimo) => ConElDibujo(() => Grafico(unidades, minimo), (dibujo, grafico) =>
    {
        dibujo.Bounds.Left.ShouldBeGreaterThanOrEqualTo(0);
        dibujo.Bounds.Top.ShouldBeGreaterThanOrEqualTo(0);
        dibujo.Bounds.Right.ShouldBeLessThanOrEqualTo(grafico.ActualWidth);
        dibujo.Bounds.Bottom.ShouldBeLessThanOrEqualTo(grafico.ActualHeight);
    });

    // Una compra al empezar el periodo sube justo por donde va el rótulo.
    [Theory]
    [InlineData(new[] { 15, 28, 26 }, 6)]
    [InlineData(new[] { 1_200, 12_500, 10_900 }, 1_200)]
    [InlineData(new[] { 12_500, 0 }, 1_200)]
    public void Dibujo_LaEscaleraNoTapaElRotuloDelMinimo(int[] unidades, int minimo)
    {
        ConElDibujo(() => Grafico(unidades, minimo, diasEntreMovimientos: 1), (dibujo, _) =>
        {
            var rotulo = Dibujos(dibujo).OfType<GlyphRunDrawing>()
                .Single(g => string.Concat(g.GlyphRun.Characters).StartsWith("Mínimo", StringComparison.Ordinal));
            var trazo = Geometrias(dibujo).Single(g => g.Pen is { Thickness: > 2 });

            trazo.Geometry.StrokeContainsWithDetail(trazo.Pen, new RectangleGeometry(rotulo.Bounds)).ShouldBe(IntersectionDetail.Empty);
        });
    }

    [Fact]
    public void Dibujo_DeUnMismoDia_LlevaHoras() => ConElDibujo(
        () => new GraficoDeExistencias
        {
            Puntos = [new(Hoy.Date.AddHours(8), 5), new(Hoy.Date.AddHours(9), 4)],
            Desde = Hoy.Date.AddHours(8),
            Hasta = Hoy.Date.AddHours(17),
            Hoy = Hoy,
        },
        (dibujo, _) => Textos(dibujo).Where(t => t.Contains(':')).Select(t => t.Split('\u00A0', ' ')[0])
            .ShouldBe(["8:00", "11:00", "2:00", "5:00"], ignoreOrder: true));

    // El último tramo llega hasta el borde aunque no haya más movimientos.
    [Fact]
    public void Dibujo_LaEscaleraBajaYSubeDondeToca() => ConElDibujo(() => Grafico([10, 20, 0], null), (dibujo, grafico) =>
    {
        var trazo = Geometrias(dibujo).Single(g => g.Pen is { Thickness: > 2 }).Geometry;
        var relleno = Geometrias(dibujo).Single(g => g.Pen is null).Geometry;

        trazo.Bounds.Right.ShouldBe(grafico.ActualWidth, 1.5);
        trazo.Bounds.Height.ShouldBe(relleno.Bounds.Height, 0.5);
        relleno.FillContains(new Point(trazo.Bounds.Right - 2, trazo.Bounds.Bottom - 2)).ShouldBeFalse();
        relleno.FillContains(new Point(trazo.Bounds.Left + 2, trazo.Bounds.Bottom - 2)).ShouldBeTrue();
    });

    [Fact]
    public void Dibujo_ConMenosDeDosPuntos_QuedaVacio() => aplicacion.Ejecutar(() =>
    {
        var grafico = Grafico([15], 6);
        grafico.Measure(new Size(500, 118));
        grafico.Arrange(new Rect(0, 0, 500, 118));

        VisualTreeHelper.GetDrawing(grafico).ShouldBeNull();
    });

    // El rótulo va sobre el relleno, que cambia con la paleta.
    [Fact]
    public void Minimo_SeLeeEnLasSeisPaletas() => aplicacion.Ejecutar(() =>
    {
        var texto = (SolidColorBrush)System.Windows.Application.Current.FindResource("TonoAdvertenciaTexto");
        foreach (var p in Paletas.Todas)
        {
            PaletasTests.Contraste(texto.Color, p.Suave).ShouldBeGreaterThanOrEqualTo(4.5, p.Nombre);
        }
    });

    // Del 20 de noviembre hasta hoy.
    private static GraficoDeExistencias Grafico(int[] unidades, int? minimo, double diasEntreMovimientos = 10.5)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var desde = new DateTime(2026, 11, 20, 8, 0, 0);
        return new GraficoDeExistencias
        {
            Puntos = [.. unidades.Select((u, i) => new PuntoDeExistencias(desde.AddDays(diasEntreMovimientos * i), u))],
            Minimo = minimo,
            Desde = desde,
            Hasta = Hoy,
            Hoy = Hoy,
        };
    }

    private void ConElDibujo(Func<GraficoDeExistencias> crear, Action<DrawingGroup, GraficoDeExistencias> prueba) => aplicacion.Ejecutar(() =>
    {
        var grafico = crear();
        var ventana = new Window { Content = grafico, Width = 560, Height = 170 };
        grafico.Height = 118;
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            prueba(VisualTreeHelper.GetDrawing(grafico), grafico);
        }
        finally
        {
            ventana.Close();
        }
    });

    private static IEnumerable<GeometryDrawing> Geometrias(DrawingGroup grupo) => Dibujos(grupo).OfType<GeometryDrawing>();

    private static List<string> Textos(DrawingGroup grupo) =>
        [.. Dibujos(grupo).OfType<GlyphRunDrawing>().Select(g => string.Concat(g.GlyphRun.Characters))];

    private static IEnumerable<Drawing> Dibujos(DrawingGroup grupo) =>
        grupo.Children.SelectMany(d => d is DrawingGroup otro ? Dibujos(otro) : [d]);
}
