using System.Globalization;
using Ledger.Desktop.Productos;
using static Ledger.Desktop.Tests.Productos.BodegaDePrueba;

namespace Ledger.Desktop.Tests.Productos;

public sealed class GrupoDeBodegaTests
{
    // El costo es un promedio y casi nunca da justo.
    [Fact]
    public void ElInventarioAPrecioReal_VaEnPesosEnteros()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var productos = new[] { Producto("Clásico", stock: 3, costo: 48_500.33m), Producto("Mom", stock: 1, costo: 50_000m) };

        GrupoDeBodega.Resumir(productos).ShouldBe("Inventario a precio real $ 195.501 · 4 unidades");
        GrupoDeBodega.De("Jeans", productos).Valor.ShouldBe("$ 195.501");
    }
}
