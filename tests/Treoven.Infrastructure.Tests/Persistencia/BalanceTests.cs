using Treoven.Application.Balance;
using Treoven.Application.Gastos;
using Treoven.Domain.Balance;
using Treoven.Domain.Common;
using Treoven.Domain.Compras;
using Treoven.Domain.Gastos;
using Treoven.Domain.Productos;
using Treoven.Domain.Ventas;
using Treoven.Infrastructure.Persistencia.Configuraciones;
using Treoven.Infrastructure.Persistencia.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace Treoven.Infrastructure.Tests.Persistencia;

public sealed class BalanceTests : IAsyncLifetime
{
    private static readonly Guid Tienda = CatalogosIniciales.Tienda;
    private static readonly Guid WhatsApp = CatalogosIniciales.WhatsApp;
    private static readonly FormaDePago Efectivo = FormasDePrueba.Efectivo;
    private static readonly DateOnly Inicio = new(2026, 12, 1);
    private static readonly DateOnly Fin = new(2026, 12, 31);

    private BaseDeDatosEnMemoria _baseDeDatos = null!;
    private VentaRepository _ventas = null!;
    private ServicioDeBalance _balance = null!;
    private Guid _libreta;
    private Guid _termo;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        var fabrica = _baseDeDatos.ComoFabrica();
        _ventas = new VentaRepository(fabrica);
        _balance = new ServicioDeBalance(new ConsultaDeBalance(fabrica), new BalanceRepository(fabrica), TimeProvider.System);

        var productos = new ProductoRepository(fabrica);
        Guid libretas = await _baseDeDatos.CrearCategoriaAsync("Libretas");
        _libreta = await CrearProductoAsync(productos, "Libreta", categoriaId: libretas, costo: 15_000m, precio: 48_000m);
        _termo = await CrearProductoAsync(productos, "Termo", categoriaId: null, costo: 7_000m, precio: 18_000m);
    }

    public ValueTask DisposeAsync() => _baseDeDatos.DisposeAsync();

    [Fact]
    public async Task Calcular_SumaVentasCostosGastosYDejaLasComprasComoInformativas()
    {
        await VenderAsync(new DateTime(2026, 12, 3, 10, 0, 0), Tienda, contado: true, comision: null, (_libreta, 2));
        await VenderAsync(new DateTime(2026, 12, 3, 15, 0, 0), WhatsApp, contado: false, comision: 10m, (_termo, 1), (_libreta, 1));
        Guid anulada = await VenderAsync(new DateTime(2026, 12, 5, 9, 0, 0), Tienda, contado: true, comision: null, (_termo, 1));
        await AnularAsync(anulada);
        await VenderAsync(new DateTime(2026, 11, 20, 9, 0, 0), Tienda, contado: true, comision: null, (_termo, 1));
        var gastos = new ServicioDeGastos(new GastoRepository(_baseDeDatos.ComoFabrica()), TimeProvider.System);
        await gastos.CrearAsync(new GastoEditado(TipoGasto.Fijo, "Arriendo", new DateOnly(2026, 12, 1), 100_000m, null, null, DeCaja: false), Cancelacion);
        await gastos.CrearAsync(new GastoEditado(TipoGasto.Variable, "Bolsas", new DateOnly(2026, 12, 2), 10_000m, null, null, DeCaja: false), Cancelacion);
        await ComprarAsync(new DateOnly(2026, 12, 2), 5, 14_000m);

        var balance = await _balance.CalcularAsync(Inicio, Fin, Cancelacion);

        var i = balance.Datos.Indicadores;
        i.VentasBrutas.ShouldBe(Money.De(162_000m));
        i.Comisiones.ShouldBe(Money.De(6_600m));
        i.CostoVendido.ShouldBe(Money.De(52_000m));
        i.GastosFijos.ShouldBe(Money.De(100_000m));
        i.GastosVariables.ShouldBe(Money.De(10_000m));
        i.Compras.ShouldBe(Money.De(70_000m));
        i.UtilidadNeta.ShouldBe(Money.De(-6_600m));
        i.DineroRecibido.ShouldBe(Money.De(96_000m));
        i.PorCobrar.ShouldBe(Money.De(66_000m));
        balance.Datos.DineroPorMetodo.ShouldBe([new MontoPorEtiqueta("Efectivo", 96_000m)]);
        balance.Datos.PorCanal.ShouldBe([new MontoPorEtiqueta("Tienda", 96_000m), new MontoPorEtiqueta("WhatsApp", 66_000m)]);
        balance.Datos.PorDia.ShouldBe([new VentasDelDia(new DateOnly(2026, 12, 3), 162_000m)]);
        balance.Datos.PorCategoria.ShouldBe([new MontoPorEtiqueta("Libretas", 144_000m), new MontoPorEtiqueta("Sin categoría", 18_000m)]);
        balance.DesdeAnterior.ShouldBe(new DateOnly(2026, 11, 1));
        balance.HastaAnterior.ShouldBe(new DateOnly(2026, 11, 30));
        balance.UtilidadAnterior.ShouldBe(11_000m);
        balance.AnteriorTieneDatos.ShouldBeTrue();
    }

    [Fact]
    public async Task CalcularIndicadores_DaLoMismoQueCalcular_SinLeerMetodosCanalesNiCategorias()
    {
        await VenderAsync(new DateTime(2026, 12, 3, 10, 0, 0), Tienda, contado: true, comision: null, (_libreta, 2));
        await VenderAsync(new DateTime(2026, 12, 4, 15, 0, 0), WhatsApp, contado: false, comision: 10m, (_termo, 1), (_libreta, 1));
        await AnularAsync(await VenderAsync(new DateTime(2026, 12, 5, 9, 0, 0), Tienda, contado: true, comision: null, (_termo, 1)));
        var gastos = new ServicioDeGastos(new GastoRepository(_baseDeDatos.ComoFabrica()), TimeProvider.System);
        await gastos.CrearAsync(new GastoEditado(TipoGasto.Fijo, "Arriendo", Inicio, 100_000m, null, null, DeCaja: false), Cancelacion);
        await gastos.CrearAsync(new GastoEditado(TipoGasto.Variable, "Bolsas", Fin, 10_000m, null, null, DeCaja: false), Cancelacion);
        await ComprarAsync(new DateOnly(2026, 12, 2), 5, 14_000m);
        var consulta = new ConsultaDeBalance(_baseDeDatos.ComoFabrica());
        var esperados = (await consulta.CalcularAsync(Inicio, Fin, Cancelacion)).Indicadores;
        _baseDeDatos.Consultas.Clear();

        var indicadores = await consulta.CalcularIndicadoresAsync(Inicio, Fin, Cancelacion);

        indicadores.ShouldBe(esperados);
        indicadores.DineroRecibido.ShouldBe(Money.De(96_000m));
        _baseDeDatos.Consultas.ShouldNotBeEmpty();
        foreach (string tabla in new[] { "MetodoPago", "CanalVenta", "Categoria" })
        {
            _baseDeDatos.Consultas.ShouldNotContain(c => c.Contains($"FROM \"{tabla}\"", StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task Inventario_AlCierreACostoYAPrecioDeVenta()
    {
        var i = (await _balance.CalcularAsync(Inicio, Fin, Cancelacion)).Datos.Indicadores;

        i.UnidadesEnStock.ShouldBe(20);
        i.InventarioACosto.ShouldBe(Money.De(220_000m));
        i.InventarioAPrecioDeVenta.ShouldBe(Money.De(660_000m));
    }

    [Fact]
    public async Task PorCobrar_DeUnMesPasado_EsLoQueSeDebiaAlCierre()
    {
        Guid fiada = await VenderAsync(new DateTime(2026, 11, 10, 9, 0, 0), WhatsApp, contado: false, comision: null, (_libreta, 1));
        Guid anuladaEnDiciembre = await VenderAsync(new DateTime(2026, 11, 12, 9, 0, 0), WhatsApp, contado: false, comision: null, (_termo, 1));
        await AnularAsync(anuladaEnDiciembre);
        await AbonarAsync(fiada, 20_000m, new DateOnly(2026, 12, 5));

        (await IndicadoresAsync(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30))).PorCobrar.ShouldBe(Money.De(66_000m));
        (await IndicadoresAsync(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 4))).PorCobrar.ShouldBe(Money.De(66_000m));
        (await IndicadoresAsync(Inicio, Fin)).PorCobrar.ShouldBe(Money.De(28_000m));
    }

    [Fact]
    public async Task Inventario_DeUnMesPasado_UsaElStockYElPrecioRealDeEseMomento()
    {
        await VenderAsync(new DateTime(2026, 12, 3, 10, 0, 0), Tienda, contado: true, comision: null, (_libreta, 2));
        await CambiarPrecioRealAsync(_termo, 9_000m, new DateTime(2026, 12, 4));

        var noviembre = await IndicadoresAsync(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));
        noviembre.UnidadesEnStock.ShouldBe(20);
        noviembre.InventarioACosto.ShouldBe(Money.De(220_000m));

        var diciembre = await IndicadoresAsync(Inicio, Fin);
        diciembre.UnidadesEnStock.ShouldBe(18);
        diciembre.InventarioACosto.ShouldBe(Money.De(210_000m));
    }

    [Fact]
    public async Task Inventario_ConElRelojAtrasado_EsElQueHay_YElDeUnMesCerradoSigueLasFechas()
    {
        await VenderAsync(new DateTime(2026, 12, 22, 18, 0, 0), Tienda, contado: true, comision: null, (_libreta, 2));
        await CambiarPrecioRealAsync(_libreta, 16_000m, new DateTime(2026, 12, 22, 17, 0, 0));
        await VenderAsync(new DateTime(2026, 12, 22, 9, 0, 0), Tienda, contado: true, comision: null, (_libreta, 1));

        var diciembre = await IndicadoresAsync(Inicio, Fin);
        (diciembre.UnidadesEnStock, diciembre.InventarioACosto).ShouldBe((17, Money.De(182_000m)));

        await VenderAsync(new DateTime(2027, 1, 3, 10, 0, 0), Tienda, contado: true, comision: null, (_libreta, 1));

        var yaCerrado = await IndicadoresAsync(Inicio, Fin);
        (yaCerrado.UnidadesEnStock, yaCerrado.InventarioACosto).ShouldBe((18, Money.De(190_000m)));
        (await IndicadoresAsync(new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 31))).UnidadesEnStock.ShouldBe(16);
    }

    [Fact]
    public async Task Guardar_NoRepiteElRangoYSePuedeEliminar()
    {
        await VenderAsync(new DateTime(2026, 12, 3, 10, 0, 0), Tienda, contado: true, comision: null, (_libreta, 1));

        (await _balance.GuardarAsync(Inicio, Fin, Cancelacion)).EsExitoso.ShouldBeTrue();
        (await _balance.GuardarAsync(Inicio, Fin, Cancelacion)).Error!.ShouldContain("ya tiene un balance guardado");

        var guardado = (await _balance.ListarGuardadosAsync(Cancelacion)).Single();
        guardado.ShouldSatisfyAllConditions(
            b => b.Desde.ShouldBe(Inicio),
            b => b.UtilidadNeta.ShouldBe(33_000m));

        (await _balance.EliminarGuardadoAsync(guardado.Id, Cancelacion)).EsExitoso.ShouldBeTrue();
        (await _balance.ListarGuardadosAsync(Cancelacion)).ShouldBeEmpty();
        (await _balance.EliminarGuardadoAsync(guardado.Id, Cancelacion)).Error.ShouldBe("Ese balance guardado ya no existe.");
    }

    [Fact]
    public async Task ConCentavos_SeMuestranPesosEnterosYSeGuardaLoExacto()
    {
        await CambiarPrecioRealAsync(_libreta, 15_000.40m, new DateTime(2026, 10, 2));
        await VenderAsync(new DateTime(2026, 11, 3, 10, 0, 0), Tienda, contado: true, comision: null, (_libreta, 1));
        await VenderAsync(new DateTime(2026, 12, 3, 10, 0, 0), Tienda, contado: true, comision: null, (_libreta, 1));
        var gastos = new ServicioDeGastos(new GastoRepository(_baseDeDatos.ComoFabrica()), TimeProvider.System);
        await gastos.CrearAsync(new GastoEditado(TipoGasto.Variable, "Bolsas", new DateOnly(2026, 12, 2), 1_000.40m, null, null, DeCaja: false), Cancelacion);

        var balance = await _balance.CalcularAsync(Inicio, Fin, Cancelacion);
        (await _balance.GuardarAsync(Inicio, Fin, Cancelacion)).EsExitoso.ShouldBeTrue();

        // Exacta: 48.000 − 15.000,40 − 1.000,40 = 31.999,20, que redondeada aparte daría 31.999.
        balance.Datos.Indicadores.UtilidadNeta.ShouldBe(Money.De(32_000m));
        balance.UtilidadAnterior.ShouldBe(33_000m);
        balance.Datos.Indicadores.InventarioACosto.ShouldBe(Money.De(190_003m));
        (await _balance.ListarGuardadosAsync(Cancelacion)).Single().UtilidadNeta.ShouldBe(32_000m);
        await using var contexto = await _baseDeDatos.ComoFabrica().CreateDbContextAsync(Cancelacion);
        (await contexto.BalancesGuardados.SingleAsync(Cancelacion)).Indicadores.UtilidadNeta.ShouldBe(Money.De(31_999.20m));
    }

    [Theory]
    [InlineData("2026-12-01", "2026-12-31", "2026-11-01", "2026-11-30")]
    [InlineData("2026-03-01", "2026-03-31", "2026-02-01", "2026-02-28")]
    [InlineData("2026-01-01", "2026-12-31", "2025-01-01", "2025-12-31")]
    [InlineData("2026-12-10", "2026-12-24", "2026-11-25", "2026-12-09")]
    [InlineData("2026-12-01", "2026-12-15", "2026-11-16", "2026-11-30")]
    public void PeriodoAnterior_MesYAnioCompletosOLosMismosDias(string desde, string hasta, string desdeAnterior, string hastaAnterior) =>
        ServicioDeBalance.PeriodoAnterior(Fecha(desde), Fecha(hasta)).ShouldBe((Fecha(desdeAnterior), Fecha(hastaAnterior)));

    [Fact]
    public async Task SinMovimientosAnteriores_LoIndica() =>
        (await _balance.CalcularAsync(Inicio, Fin, Cancelacion)).AnteriorTieneDatos.ShouldBeFalse();

    private static DateOnly Fecha(string texto) => DateOnly.Parse(texto, System.Globalization.CultureInfo.InvariantCulture);

    private static async Task<Guid> CrearProductoAsync(
        ProductoRepository repositorio, string nombre, Guid? categoriaId, decimal costo, decimal precio)
    {
        var fecha = new DateTime(2026, 10, 1);
        var producto = Producto.Crear(
            new DatosDeProducto(null, nombre, categoriaId, Money.De(costo), Money.De(precio), null), fecha).Valor;
        await repositorio.AgregarAsync(producto, producto.RegistrarStockInicial(10, fecha).Valor, Cancelacion);
        return producto.Id;
    }

    private async Task<Guid> VenderAsync(
        DateTime fecha, Guid canal, bool contado, decimal? comision, params (Guid Producto, int Cantidad)[] lineas)
    {
        var productos = await _ventas.ObtenerProductosAsync(lineas.Select(l => l.Producto), Cancelacion);
        var cliente = contado ? null : Cliente.Crear($"Cliente {fecha.Ticks}", null, fecha).Valor;
        var datos = new DatosDeVenta(
            cliente,
            canal,
            contado ? CondicionDePago.Contado : CondicionDePago.Credito,
            comision is decimal c ? Percentage.De(c) : null,
            Efectivo,
            Money.Cero,
            [.. lineas.Select(l => new LineaDeVenta(productos[l.Producto], l.Cantidad, productos[l.Producto].PrecioVenta))]);
        var (venta, movimientos) = Venta.Registrar(datos, fecha).Valor;
        await _ventas.RegistrarAsync(venta, [.. productos.Values], movimientos, Cancelacion);
        return venta.Id;
    }

    private async Task AnularAsync(Guid ventaId)
    {
        var venta = (await _ventas.ObtenerAsync(ventaId, Cancelacion))!;
        var productos = await _ventas.ObtenerProductosPorPresentacionAsync(
            venta.Lineas.Select(l => l.PresentacionId), Cancelacion);
        var movimientos = venta.Anular("Error", productos, new DateTime(2026, 12, 6)).Valor;
        await _ventas.GuardarCambiosAsync(venta, [.. productos.Values], movimientos, Cancelacion);
    }

    private async Task<IndicadoresDeBalance> IndicadoresAsync(DateOnly desde, DateOnly hasta) =>
        (await _balance.CalcularAsync(desde, hasta, Cancelacion)).Datos.Indicadores;

    private async Task AbonarAsync(Guid ventaId, decimal monto, DateOnly fecha)
    {
        var venta = (await _ventas.ObtenerAsync(ventaId, Cancelacion))!;
        venta.RegistrarAbono(Money.De(monto), Efectivo, fecha, new DateTime(2026, 12, 20)).EsExitoso.ShouldBeTrue();
        await _ventas.GuardarCambiosAsync(venta, [], [], Cancelacion);
    }

    private async Task CambiarPrecioRealAsync(Guid productoId, decimal costo, DateTime fecha)
    {
        var repositorio = new ProductoRepository(_baseDeDatos.ComoFabrica());
        var producto = (await repositorio.ObtenerAsync(productoId, Cancelacion))!;
        var ajuste = producto.Actualizar(
            new DatosDeProducto(producto.Codigo, producto.Nombre, producto.CategoriaId, Money.De(costo), producto.PrecioVenta, producto.StockMinimo),
            fecha).Valor;
        await repositorio.ActualizarAsync(producto, ajuste, Cancelacion);
    }

    private async Task ComprarAsync(DateOnly fecha, int cantidad, decimal costo)
    {
        var compras = new CompraRepository(_baseDeDatos.ComoFabrica());
        var productos = await compras.ObtenerProductosAsync([_termo], Cancelacion);
        var (compra, movimientos) = Compra.Registrar(
            Proveedor.Crear("Temu", null).Valor, fecha, null, Money.Cero,
            [new LineaDeCompra(productos[_termo], cantidad, Money.De(costo))], new DateTime(2026, 12, 2)).Valor;
        await compras.RegistrarAsync(compra, [.. productos.Values], movimientos, Cancelacion);
    }
}
