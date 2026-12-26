using Treoven.Domain.Common;
using Treoven.Domain.Productos;

namespace Treoven.Domain.Tests.Productos;

public sealed class PresentacionTests
{
    private static readonly DateTime Ahora = new(2026, 12, 21, 10, 0, 0);

    private static DatosDeProducto DatosValidos() =>
        new(null, "Libreta larga con pasta", null, Money.De(14_900m), Money.De(35_000m), null);

    [Fact]
    public void Crear_un_producto_crea_una_sola_presentacion_con_su_codigo()
    {
        var producto = Producto.Crear(DatosValidos() with { Codigo = "7702001" }, Ahora).Valor!;

        producto.Presentaciones.Count.ShouldBe(1);
        producto.PresentacionUnica.Codigo.ShouldBe("7702001");
        producto.PresentacionUnica.ProductoId.ShouldBe(producto.Id);
        producto.PresentacionUnica.Costo.ShouldBe(Money.De(14_900m));
        producto.Codigo.ShouldBe("7702001");
    }

    [Fact]
    public void El_stock_y_el_kardex_quedan_en_la_presentacion()
    {
        var producto = Producto.Crear(DatosValidos(), Ahora).Valor!;

        var movimiento = producto.RegistrarStockInicial(5, Ahora).Valor!;

        movimiento.PresentacionId.ShouldBe(producto.PresentacionUnica.Id);
        movimiento.Presentacion.ShouldBeSameAs(producto.PresentacionUnica);
        producto.PresentacionUnica.StockActual.ShouldBe(5);
        producto.StockActual.ShouldBe(5);
    }

    [Fact]
    public void Ajustar_por_debajo_de_cero_se_rechaza_en_la_presentacion()
    {
        var producto = Producto.Crear(DatosValidos(), Ahora).Valor!;
        producto.RegistrarStockInicial(2, Ahora);

        producto.Ajustar(-3, "Conteo físico", Ahora).EsExitoso.ShouldBeFalse();

        producto.PresentacionUnica.StockActual.ShouldBe(2);
    }

    [Fact]
    public void Actualizar_cambia_el_codigo_y_el_costo_de_la_presentacion()
    {
        var producto = Producto.Crear(DatosValidos() with { Codigo = "7702001" }, Ahora).Valor!;

        producto.Actualizar(DatosValidos() with { Codigo = " 7702002 ", Costo = Money.De(16_000m) }, Ahora);

        producto.PresentacionUnica.Codigo.ShouldBe("7702002");
        producto.PresentacionUnica.Costo.ShouldBe(Money.De(16_000m));
        producto.Costo.ShouldBe(Money.De(16_000m));
    }
}
