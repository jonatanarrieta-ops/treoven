using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Ledger.Desktop.Common;
using Ledger.Desktop.Tests.Dobles;

namespace Ledger.Desktop.Tests.Common;

[Collection(nameof(AplicacionDePrueba))]
public sealed class FilaDeCifrasTests(AplicacionDePrueba aplicacion)
{
    private static readonly Size SinLimite = new(double.PositiveInfinity, double.PositiveInfinity);

    [Fact]
    public void SinCuadros_NoOcupaNada() => aplicacion.Ejecutar(() =>
    {
        var fila = new FilaDeCifras();

        fila.Measure(new Size(300, 200));
        fila.Arrange(new Rect(0, 0, 300, 200));

        fila.DesiredSize.ShouldBe(default);
    });

    [Fact]
    public void SinLimiteDeAncho_VanEnUnaLineaDelAnchoDelMayor() => aplicacion.Ejecutar(() =>
    {
        var fila = Con(80, 100, 60);

        fila.Measure(SinLimite);
        fila.Arrange(new Rect(fila.DesiredSize));

        fila.DesiredSize.ShouldBe(new Size(316, 20));
        Lugares(fila).ShouldBe([new(0, 0, 100, 20), new(108, 0, 100, 20), new(216, 0, 100, 20)]);
    });

    // Al medir de nuevo un cuadro que no cabe, pide menos: si al acomodar se contara con eso, el reparto sería otro.
    [Fact]
    public void ConUnCuadroQueNoCabe_AcomodaConElMismoRepartoConQueMidio() => aplicacion.Ejecutar(() =>
    {
        var fila = Con(300, 40, 50);

        fila.Measure(new Size(208, 200));
        fila.Arrange(new Rect(0, 0, 208, fila.DesiredSize.Height));

        fila.DesiredSize.ShouldBe(new Size(208, 48));
        Lugares(fila).ShouldBe([new(0, 0, 100, 20), new(108, 0, 100, 20), new(0, 28, 208, 20)]);
    });

    // El sitio que le dan puede no ser el que le ofrecieron: las líneas son las que se midieron, y caben en el alto pedido.
    [Theory]
    [InlineData(208, 400, 2)]
    [InlineData(400, 208, 1)]
    public void ConOtroAnchoAlAcomodar_ConservaLasLineas(double medido, double acomodado, int lineas) => aplicacion.Ejecutar(() =>
    {
        var fila = Con(100, 100, 100);

        fila.Measure(new Size(medido, 200));
        fila.Arrange(new Rect(0, 0, acomodado, 200));

        Lugares(fila).Select(l => l.Y).Distinct().Count().ShouldBe(lineas);
        Lugares(fila).Max(l => l.Bottom).ShouldBe(fila.DesiredSize.Height);
    });

    private static FilaDeCifras Con(params double[] anchos)
    {
        var fila = new FilaDeCifras();
        foreach (double ancho in anchos)
        {
            fila.Children.Add(new Border { Child = new Border { Width = ancho, Height = 20 } });
        }

        return fila;
    }

    private static List<Rect> Lugares(FilaDeCifras fila) =>
        [.. fila.Children.Cast<FrameworkElement>().Select(LayoutInformation.GetLayoutSlot)];
}
