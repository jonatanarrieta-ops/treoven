using Treoven.Application.Inventario;
using Treoven.Desktop.Inventario;
using Treoven.Desktop.Productos;
using Treoven.Domain.Inventario;
using static Treoven.Desktop.Tests.Productos.BodegaDePrueba;
using static Treoven.Desktop.Tests.Productos.MovimientosFalsos;

namespace Treoven.Desktop.Tests.Productos;

public sealed class FichaDeProductoViewModelTests
{
    private readonly BodegaDePrueba _bodega = new();

    private FichaDeProductoViewModel Ficha => _bodega.Ficha;

    [Fact]
    public async Task Mostrar_DiceCodigoCategoriaMinimoYGanancia()
    {
        await Ficha.MostrarAsync(Producto("Bota", "Zapatos", "7702", minimo: 5, costo: 48_500m, precio: 89_000m));

        Ficha.Detalle.ShouldBe("Código 7702 · Zapatos · mínimo 5");
        Ficha.Ganancia.ShouldBe("45 %");
    }

    [Fact]
    public async Task Mostrar_SinCodigoNiCategoriaNiPrecio_NoDejaHuecos()
    {
        await Ficha.MostrarAsync(Producto("Regalo", precio: 0m, activo: false));

        Ficha.Detalle.ShouldBe("Inactivo · Sin categoría");
        Ficha.Ganancia.ShouldBe("—");
        Ficha.SinMovimientos.ShouldBeTrue();
    }

    [Fact]
    public async Task Movimientos_PideTresYLosNombraPorLaPersona()
    {
        _bodega.Inventario.AlConsultar = _ => Movimientos(
            Movimiento(TipoMovimiento.SalidaVenta, -2, 1, new DateTime(2026, 12, 15, 9, 48, 0), "Carolina Ríos"),
            Movimiento(TipoMovimiento.AjusteNegativo, -1, 3, new DateTime(2026, 12, 14, 9, 0, 0), motivo: "Daño"),
            Movimiento(TipoMovimiento.AjusteDeCosto, 0, 4, new DateTime(2026, 12, 9, 9, 0, 0)),
            Movimiento(TipoMovimiento.EntradaCompra, 4, 4, new DateTime(2026, 11, 28, 9, 0, 0), "Textiles del Norte"));

        await Ficha.MostrarAsync(Producto("Bota"));

        _bodega.Inventario.UltimaCantidad.ShouldBe(3);
        Ficha.SinMovimientos.ShouldBeFalse();
        Ficha.Movimientos.Select(m => (m.Sentido, m.Titulo, m.Cambio)).ShouldBe(
        [
            (SentidoDeMovimiento.Sale, "Venta a Carolina Ríos", "−2 · queda 1"),
            (SentidoDeMovimiento.Ajuste, "Ajuste: daño", "−1 · quedan 3"),
            (SentidoDeMovimiento.Ajuste, "Cambio de precio real", "quedan 4"),
            (SentidoDeMovimiento.Entra, "Compra a Textiles del Norte", "+4 · quedan 4"),
        ]);
        Ficha.Movimientos[0].Cuando.ShouldStartWith("Hoy");
        Ficha.Movimientos[1].Cuando.ShouldStartWith("Ayer");
        Ficha.Movimientos[3].Cuando.ShouldStartWith("28 nov");
    }

    [Fact]
    public async Task PasarRapidoDeUnoAOtro_QuedanLosMovimientosDelUltimo()
    {
        var lento = Producto("Lento");
        var demora = new TaskCompletionSource<IReadOnlyList<MovimientoDeKardex>>();
        _bodega.Inventario.AlConsultar = id => id == lento.Producto.Id
            ? demora.Task
            : Movimientos(Movimiento(TipoMovimiento.StockInicial, 5, 5, Hoy));

        var primera = Ficha.MostrarAsync(lento);
        Ficha.SinMovimientos.ShouldBeFalse();
        await Ficha.MostrarAsync(Producto("Rápido"));
        demora.SetResult([]);
        await primera;

        Ficha.Producto!.Producto.Nombre.ShouldBe("Rápido");
        Ficha.Movimientos.ShouldHaveSingleItem();
        Ficha.SinMovimientos.ShouldBeFalse();
    }

    [Fact]
    public async Task Editar_AvisaSoloSiHuboCambios()
    {
        var bota = _bodega.Agregar(Producto("Bota"));
        int cambios = 0;
        Ficha.Cambio += (_, _) => cambios++;
        await Ficha.MostrarAsync(bota);

        await Ficha.EditarCommand.ExecuteAsync(null);
        cambios.ShouldBe(0);

        _bodega.Editor.AlGuardar = () => { };
        await Ficha.EditarCommand.ExecuteAsync(null);

        cambios.ShouldBe(1);
        _bodega.Editor.Editados.ShouldAllBe(id => id == bota.Producto.Id);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task VerMovimientosYAjustarStock_AbrenSuPagina(bool ajustar)
    {
        var bota = Producto("Bota");
        await Ficha.MostrarAsync(bota);

        (ajustar ? Ficha.AjustarStockCommand : Ficha.VerMovimientosCommand).Execute(null);

        _bodega.Navegador.Pagina.ShouldBe(typeof(KardexPage));
        _bodega.PorAbrir.Tomar().ShouldBe((bota.Producto.Id, ajustar));
    }

    private static Task<IReadOnlyList<MovimientoDeKardex>> Movimientos(params MovimientoDeKardex[] movimientos) =>
        Task.FromResult<IReadOnlyList<MovimientoDeKardex>>(movimientos);
}
