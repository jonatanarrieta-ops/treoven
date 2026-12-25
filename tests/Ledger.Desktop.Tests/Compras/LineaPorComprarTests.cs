using System.Globalization;
using Ledger.Application.Productos;
using Ledger.Desktop.Common;
using Ledger.Desktop.Compras;

namespace Ledger.Desktop.Tests.Compras;

public sealed class LineaPorComprarTests
{
    public LineaPorComprarTests() => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");

    // El precio real es un promedio: redondearlo guardaría otra cosa que la que tiene el producto.
    [Theory]
    [InlineData(14_900, "14.900")]
    [InlineData(53_629.24, "53.629,24")]
    [InlineData(0, "0")]
    public void Nueva_UnaUnidadAlPrecioRealDeHoy_ConSusCentavos(double costo, string escrito)
    {
        var linea = Crear((decimal)costo);

        (linea.TextoCantidad, linea.TextoCosto).ShouldBe(("1", escrito));
        (linea.Cantidad, linea.Costo, linea.Subtotal).ShouldBe((1, (decimal)costo, (decimal)costo));
        linea.Error.ShouldBeNull();
    }

    [Theory]
    [InlineData("20", "52.000", 20, 52_000, 1_040_000)]
    [InlineData(" 3 ", "$ 1.500,50", 3, 1_500.5, 4_501.5)]
    [InlineData("1.250", "52.000", 1_250, 52_000, 65_000_000)]
    [InlineData("1250", "12500000", 1_250, 12_500_000, 15_625_000_000)]
    [InlineData("999999", "52.000", 999_999, 52_000, 51_999_948_000)]
    public void Escribir_CuentaLoQueSeVe(string cantidad, string costo, int unidades, double valor, double subtotal)
    {
        var linea = Escribir(cantidad, costo);

        (linea.Cantidad, linea.Costo, linea.Subtotal).ShouldBe((unidades, (decimal)valor, (decimal)subtotal));
        linea.Error.ShouldBeNull();
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-2")]
    [InlineData("")]
    [InlineData("dos")]
    [InlineData("2,5")]
    [InlineData("1.00")]
    [InlineData("0.500")]
    [InlineData("7701234567890")]
    public void CantidadMalEscrita_NoSumaYLoDice(string cantidad)
    {
        var linea = Escribir(cantidad, "52.000");

        (linea.Cantidad, linea.Subtotal).ShouldBe((0, 0m));
        linea.Error.ShouldBe("La cantidad debe ser un número entero mayor que cero.");
    }

    // Un código de barras corto sí cabe en un entero.
    [Theory]
    [InlineData("1000000")]
    [InlineData("77012345")]
    public void CantidadEnorme_NoSumaYLoDice(string cantidad)
    {
        var linea = Escribir(cantidad, "52.000");

        (linea.Cantidad, linea.Subtotal).ShouldBe((0, 0m));
        linea.Error.ShouldBe("La cantidad no puede pasar de 999.999.");
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("abc")]
    [InlineData("-1")]
    [InlineData("45.50")]
    [InlineData("1000000000000")]
    public void CostoMalEscrito_NoSumaYLoDice(string costo)
    {
        var linea = Escribir("4", costo);

        (linea.Costo, linea.Subtotal).ShouldBe((0m, 0m));
        linea.Error.ShouldBe("Escriba el precio de compra por unidad, por ejemplo 15.600.");
    }

    [Theory]
    [InlineData("999.999", "999.999.999.999")]
    [InlineData("2", "500.000.000.000")]
    public void SubtotalDemasiadoGrande_NoSumaYLoDice(string cantidad, string costo)
    {
        var linea = Escribir(cantidad.Replace(".", string.Empty, StringComparison.Ordinal), costo);

        linea.Error.ShouldBe("El valor es demasiado grande. Revise la cantidad y el precio de compra.");
        linea.Subtotal.ShouldBe(0m);
    }

    [Fact]
    public void SubtotalEnElLimite_SeAcepta()
    {
        var linea = Escribir("3", "333.333.333.333");

        (linea.Error, linea.Subtotal).ShouldBe((null, 999_999_999_999m));
    }

    [Fact]
    public void CostoCero_EsMercanciaRegalada()
    {
        var linea = Escribir("4", "0");

        linea.Subtotal.ShouldBe(0m);
        linea.Error.ShouldBeNull();
    }

    [Fact]
    public void Escribir_AvisaElSubtotalYElError()
    {
        var linea = Crear(14_900m);
        var avisos = new List<string?>();
        linea.PropertyChanged += (_, e) => avisos.Add(e.PropertyName);

        linea.TextoCantidad = "2";
        avisos.ShouldBe(["TextoCantidad", "Cantidad", "Subtotal", "Error"], ignoreOrder: true);

        avisos.Clear();
        linea.TextoCosto = "1.000";
        avisos.ShouldBe(["TextoCosto", "Costo", "Subtotal", "Error"], ignoreOrder: true);
    }

    [Theory]
    [InlineData(8, "Hay 8 en la tienda")]
    [InlineData(1, "Hay 1 en la tienda")]
    [InlineData(1_250, "Hay 1.250 en la tienda")]
    [InlineData(0, "No hay en la tienda")]
    public void Producto_DiceCuantosHay(int stock, string esperado)
    {
        var producto = Producto(14_900m, stock);

        producto.EnLaTienda.ShouldBe(esperado);
        producto.Lectura.ShouldBe($"Agregar Libreta larga. {esperado}");
    }

    private static LineaPorComprar Escribir(string cantidad, string costo)
    {
        var linea = Crear(14_900m);
        linea.TextoCantidad = cantidad;
        linea.TextoCosto = costo;
        return linea;
    }

    private static LineaPorComprar Crear(decimal costo) => new(Producto(costo));

    private static ProductoPorComprar Producto(decimal costo, int stock = 3) => new(
        new ProductoResumen(Guid.CreateVersion7(), null, "Libreta larga", null, costo, 48_000m, stock, null, null, true),
        new FotoDeMuestra("Libreta larga", null));
}
