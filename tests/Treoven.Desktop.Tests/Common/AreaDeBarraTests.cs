using System.Windows;
using System.Windows.Controls;
using Treoven.Desktop.Common;
using Treoven.Desktop.Tests.Dobles;

namespace Treoven.Desktop.Tests.Common;

[Collection(nameof(AplicacionDePrueba))]
public sealed class AreaDeBarraTests(AplicacionDePrueba aplicacion)
{
    [Theory]
    [InlineData(1, 0, 200)]
    [InlineData(0.5, 0, 100)]
    [InlineData(0.25, 0, 50)]
    [InlineData(0, 7, 7)]
    public void LaBarra_MideSuParteDelAlto_YSeApoyaAbajo(double parte, double minimo, double esperado) => aplicacion.Ejecutar(() =>
    {
        var barra = new Border();
        var area = new AreaDeBarra { Parte = parte, AltoMinimo = minimo, Child = barra };

        area.Measure(new Size(40, 200));
        area.Arrange(new Rect(0, 0, 40, 200));

        barra.ActualHeight.ShouldBe(esperado);
        barra.TranslatePoint(new Point(0, barra.ActualHeight), area).Y.ShouldBe(200);
    });
}
