using System.Globalization;
using Ivranoq.Desktop.Productos;
using static Ivranoq.Desktop.Tests.Productos.BodegaDePrueba;

namespace Ivranoq.Desktop.Tests.Productos;

public sealed class GrupoDeBodegaTests
{
    [Fact]
    public void ElInventarioAPrecioReal_VaEnPesosEnteros()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var productos = new[] { Producto("Clásico", stock: 3, costo: 48_500.33m), Producto("Mom", stock: 1, costo: 50_000m) };

        GrupoDeBodega.Resumir(productos).ShouldBe("Inventario a precio real $ 195.501 · 4 unidades");
        GrupoDeBodega.De("Jeans", productos).Valor.ShouldBe("$ 195.501");
    }

    // Los inactivos no suman aquí, pero sí en Balance: por eso se dice aparte lo que valen.
    [Theory]
    [InlineData(10, 1_000, " · más 10 unidades de inactivos por $\u00a010.000")]
    [InlineData(1, 1_000, " · más 1 unidad de inactivos por $\u00a01.000")]
    [InlineData(2, 0, " · más 2 unidades de inactivos por $\u00a00")]
    [InlineData(0, 1_000, "")]
    public void LosInactivosConUnidades_SeDicenAparte(int unidades, int costo, string esperado)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var productos = new[] { Producto("Clásico", stock: 3, costo: 5_000m), Producto("Retirado", stock: unidades, costo: costo, activo: false) };

        GrupoDeBodega.Resumir(productos).ShouldBe($"Inventario a precio real $ 15.000 · 3 unidades{esperado}");
    }
}
