using Ledger.Application.Balance;
using Ledger.Application.Inicio;
using Ledger.Application.Ventas;
using Ledger.Domain.Common;
using Ledger.Domain.Gastos;
using Ledger.Domain.Productos;
using Ledger.Domain.Ventas;
using Ledger.Infrastructure.Persistencia.Configuraciones;
using Ledger.Infrastructure.Persistencia.Repositorios;

namespace Ledger.Infrastructure.Tests.Persistencia;

// Inicio repite cifras de otras pantallas: con los mismos datos tienen que decir lo mismo.
public sealed class ResumenDeInicioTests : IAsyncLifetime
{
    private static readonly DateTime Ahora = new(2026, 12, 5, 18, 0, 0);
    private static readonly DateOnly Hoy = DateOnly.FromDateTime(Ahora);

    private BaseDeDatosEnMemoria _baseDeDatos = null!;
    private VentaRepository _ventas = null!;
    private ConsultaDeVentas _consultaDeVentas = null!;
    private ConsultaDeClientes _consultaDeClientes = null!;
    private ConsultaDeBalance _consultaDeBalance = null!;
    private ServicioDeInicio _inicio = null!;
    private ProductoRepository _productos = null!;
    private Guid _libreta;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        var fabrica = _baseDeDatos.ComoFabrica();
        var productos = new ProductoRepository(fabrica);
        _ventas = new VentaRepository(fabrica);
        _consultaDeVentas = new ConsultaDeVentas(fabrica);
        _consultaDeClientes = new ConsultaDeClientes(fabrica);
        _consultaDeBalance = new ConsultaDeBalance(fabrica);
        _productos = productos;
        _inicio = InicioEn(Ahora);
        var producto = Producto.Crear(
            new DatosDeProducto(null, "Libreta", null, Money.De(10_000m), Money.De(40_000m), 6), Ahora).Valor;
        await productos.AgregarAsync(
            producto, producto.RegistrarStockInicial(10, Ahora.AddYears(-1)).Valor, Cancelacion);
        _libreta = producto.Id;
    }

    public ValueTask DisposeAsync() => _baseDeDatos.DisposeAsync();

    [Fact]
    public async Task LasCifras_CoincidenConVentasClientesYBalance()
    {
        await VenderAsync("Laura", Ahora.AddDays(-40), credito: true, precio: 50_000m);
        await VenderAsync("Marta", Ahora.AddDays(-4), credito: true, precio: 30_000m);
        await VenderAsync(null, Ahora.AddDays(-13), credito: false, precio: 45_000m);
        await VenderAsync(null, Ahora.AddHours(-2), credito: false, precio: 40_000m);
        await AnularAsync(await VenderAsync("Laura", Ahora.AddHours(-1), credito: true, precio: 900_000m));

        var resumen = await _inicio.ObtenerAsync(Cancelacion);

        var deHoy = await _consultaDeVentas.BuscarAsync(new FiltroVentas(Desde: Hoy, Hasta: Hoy), Cancelacion);
        var clientes = await _consultaDeClientes.BuscarAsync(new FiltroClientes(), Hoy, Cancelacion);
        var delMes = (await _consultaDeBalance.CalcularAsync(
            new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), Cancelacion)).Indicadores;
        (resumen.VendidoHoy, resumen.VentasDeHoy).ShouldBe((40_000m, 1));
        resumen.VendidoHoy.ShouldBe(deHoy.TotalVendido);
        (resumen.PorCobrar, resumen.ClientesQueDeben, resumen.ClientesVencidos).ShouldBe((80_000m, 2, 1));
        resumen.PorCobrar.ShouldBe(deHoy.PorCobrar);
        resumen.ClientesQueDeben.ShouldBe(deHoy.ClientesQueDeben);
        (resumen.PorCobrar, resumen.ClientesQueDeben, resumen.ClientesVencidos)
            .ShouldBe((clientes.PorCobrar, clientes.ClientesQueDeben, clientes.ClientesVencidos));
        (resumen.VendidoDelMes, resumen.GananciaDelMes).ShouldBe((70_000m, 50_000m));
        (resumen.VendidoDelMes, resumen.GananciaDelMes).ShouldBe((delMes.VentasBrutas.Valor, delMes.UtilidadNeta.Valor));
        resumen.GananciaDelMesAnterior.ShouldBe(35_000m);
        resumen.UltimosDias.Count.ShouldBe(14);
        resumen.UltimosDias.Where(d => d.Monto > 0).ShouldBe(
        [
            new VentasDelDia(Hoy.AddDays(-13), 45_000m), new VentasDelDia(Hoy.AddDays(-4), 30_000m), new VentasDelDia(Hoy, 40_000m),
        ]);
        resumen.PorReponer.ShouldBe([new ProductoPorReponer(_libreta, "Libreta", null, 6, 6)]);
    }

    // Con los centavos de un costo promedio, redondear en momentos distintos daría cifras que difieren en un peso.
    [Fact]
    public async Task LaGanancia_ConCentavos_EsLaMismaQueLaDeBalance()
    {
        var producto = (await _productos.ObtenerAsync(_libreta, Cancelacion))!;
        var ajuste = producto.Actualizar(
            new DatosDeProducto(null, "Libreta", null, Money.De(10_000.40m), Money.De(40_000m), 6), Ahora.AddMonths(-2)).Valor;
        await _productos.ActualizarAsync(producto, ajuste, Cancelacion);
        var gastos = new GastoRepository(_baseDeDatos.ComoFabrica());
        foreach (var dia in new[] { Ahora.AddMonths(-1), Ahora })
        {
            await VenderEnAsync(dia, 40_000m);
            await gastos.AgregarAsync(
                Gasto.Crear(
                    new DatosDeGasto(
                        TipoGasto.Variable, "Bolsas", DateOnly.FromDateTime(dia), Money.De(1_000.40m), null, null, DeCaja: false),
                    dia).Valor,
                Cancelacion);
        }

        var resumen = await _inicio.ObtenerAsync(Cancelacion);

        var delMes = await new ServicioDeBalance(
                _consultaDeBalance, new BalanceRepository(_baseDeDatos.ComoFabrica()), new RelojFijo(Ahora))
            .CalcularAsync(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), Cancelacion);
        (resumen.GananciaDelMes, resumen.GananciaDelMesAnterior).ShouldBe((29_000m, 29_000m));
        (resumen.GananciaDelMes, resumen.GananciaDelMesAnterior)
            .ShouldBe((delMes.Datos.Indicadores.UtilidadNeta.Valor, delMes.UtilidadAnterior));
    }

    // El primer y el último instante de cada día, mes y año caen donde deben. El 5 de enero, los 14 días empiezan el 23.
    [Fact]
    public async Task ElCambioDeDiaDeMesYDeAno_NoCorreNingunaVenta()
    {
        var ultimoInstante = new TimeSpan(23, 59, 59);
        await VenderEnAsync(new DateTime(2026, 11, 30) + ultimoInstante, 11_000m);
        await VenderEnAsync(new DateTime(2026, 12, 1), 20_000m);
        await VenderEnAsync(new DateTime(2026, 12, 31) + ultimoInstante, 30_000m);
        await VenderEnAsync(new DateTime(2027, 1, 1), 40_000m);
        await VenderEnAsync(new DateTime(2027, 1, 4) + ultimoInstante, 50_000m);
        await VenderEnAsync(new DateTime(2027, 1, 5), 60_000m);

        var resumen = await InicioEn(new DateTime(2027, 1, 5)).ObtenerAsync(Cancelacion);

        resumen.Hoy.ShouldBe(new DateOnly(2027, 1, 5));
        (resumen.VendidoHoy, resumen.VentasDeHoy).ShouldBe((60_000m, 1));
        (resumen.VendidoDelMes, resumen.GananciaDelMes).ShouldBe((150_000m, 120_000m));
        resumen.GananciaDelMesAnterior.ShouldBe(30_000m);
        (resumen.UltimosDias[0].Dia, resumen.UltimosDias[^1].Dia).ShouldBe((new DateOnly(2026, 12, 23), new DateOnly(2027, 1, 5)));
        resumen.UltimosDias.Where(d => d.Monto > 0).ShouldBe(
        [
            new VentasDelDia(new DateOnly(2026, 12, 31), 30_000m), new VentasDelDia(new DateOnly(2027, 1, 1), 40_000m),
            new VentasDelDia(new DateOnly(2027, 1, 4), 50_000m), new VentasDelDia(new DateOnly(2027, 1, 5), 60_000m),
        ]);
    }

    [Fact]
    public async Task UnaVentaAnulada_NoEsHaberVendido()
    {
        (await _consultaDeVentas.HayVentasAsync(Cancelacion)).ShouldBeFalse();
        Guid venta = await VenderAsync(null, Ahora, credito: false, precio: 40_000m);
        (await _consultaDeVentas.HayVentasAsync(Cancelacion)).ShouldBeTrue();

        await AnularAsync(venta);

        (await _consultaDeVentas.HayVentasAsync(Cancelacion)).ShouldBeFalse();
    }

    private ServicioDeInicio InicioEn(DateTime ahora) => new(
        _consultaDeBalance, _consultaDeVentas, _consultaDeClientes, _productos, new RelojFijo(ahora));

    private Task<Guid> VenderEnAsync(DateTime fecha, decimal precio) =>
        VenderAsync(null, fecha, credito: false, precio);

    private async Task<Guid> VenderAsync(string? cliente, DateTime fecha, bool credito, decimal precio)
    {
        var comprador = cliente is null ? null
            : await _ventas.BuscarClienteAsync(TextoDeBusqueda.Normalizar(cliente), Cancelacion)
                ?? Cliente.Crear(cliente, null, fecha).Valor;
        var productos = await _ventas.ObtenerProductosAsync([_libreta], Cancelacion);
        var datos = new DatosDeVenta(
            comprador, CatalogosIniciales.Tienda, credito ? CondicionDePago.Credito : CondicionDePago.Contado, null,
            FormasDePrueba.Efectivo, Money.Cero, [new LineaDeVenta(productos[_libreta], 1, Money.De(precio))]);
        var (venta, movimientos) = Venta.Registrar(datos, fecha).Valor;
        await _ventas.RegistrarAsync(venta, [.. productos.Values], movimientos, Cancelacion);
        return venta.Id;
    }

    private async Task AnularAsync(Guid ventaId)
    {
        var venta = (await _ventas.ObtenerAsync(ventaId, Cancelacion))!;
        var productos = await _ventas.ObtenerProductosPorPresentacionAsync(
            venta.Lineas.Select(l => l.PresentacionId), Cancelacion);
        var movimientos = venta.Anular("Error", productos, Ahora).Valor;
        await _ventas.GuardarCambiosAsync(venta, [.. productos.Values], movimientos, Cancelacion);
    }

    private sealed class RelojFijo(DateTime ahora) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => new(ahora, TimeSpan.Zero);
    }
}
