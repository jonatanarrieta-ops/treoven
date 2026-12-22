using Ledger.Application.Balance;
using Ledger.Application.Inicio;
using Ledger.Application.Tests.Dobles;
using Ledger.Application.Ventas;
using Ledger.Domain.Balance;
using Ledger.Domain.Common;
using Ledger.Domain.Productos;
using Ledger.Domain.Ventas;

namespace Ledger.Application.Tests.Inicio;

public sealed class ServicioDeInicioTests
{
    private static readonly DateOnly Hoy = new(2026, 12, 5);

    private readonly MovimientosFalsos _movimientos = new();
    private readonly CarteraFalsa _cartera = new();
    private readonly ProductosEnMemoria _productos = new();
    private readonly ServicioDeInicio _servicio;

    public ServicioDeInicioTests() =>
        _servicio = new ServicioDeInicio(_movimientos, _movimientos, _cartera, _productos, new RelojFijo(Hoy));

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    // El 5 de diciembre, los catorce días empiezan el mes anterior.
    [Fact]
    public async Task Obtener_TraeCatorceDiasTerminandoHoy_ConCerosDondeNoHuboVentas()
    {
        _movimientos.Vender(new DateOnly(2026, 11, 21), 5_000m);
        _movimientos.Vender(new DateOnly(2026, 11, 22), 10_000m);
        _movimientos.Vender(new DateOnly(2026, 12, 1), 20_000m);
        _movimientos.Vender(new DateOnly(2026, 12, 1), 30_000m);
        _movimientos.Vender(Hoy, 40_000m);

        var resumen = await _servicio.ObtenerAsync(Cancelacion);

        resumen.UltimosDias.Select(d => d.Dia).ShouldBe(Enumerable.Range(0, 14).Select(i => Hoy.AddDays(i - 13)));
        resumen.UltimosDias.Where(d => d.Monto > 0).ShouldBe(
        [
            new VentasDelDia(new DateOnly(2026, 11, 22), 10_000m),
            new VentasDelDia(new DateOnly(2026, 12, 1), 50_000m),
            new VentasDelDia(Hoy, 40_000m),
        ]);
    }

    [Fact]
    public async Task Obtener_LasAnuladasNoCuentan()
    {
        _movimientos.Vender(Hoy, 40_000m);
        _movimientos.Vender(Hoy, 90_000m, anulada: true);

        var resumen = await _servicio.ObtenerAsync(Cancelacion);

        resumen.VendidoHoy.ShouldBe(40_000m);
        resumen.VentasDeHoy.ShouldBe(1);
        resumen.VendidoDelMes.ShouldBe(40_000m);
        resumen.UltimosDias[^1].Monto.ShouldBe(40_000m);
    }

    [Fact]
    public async Task Obtener_ElMesYElAnteriorVanCompletos()
    {
        _movimientos.Vender(new DateOnly(2026, 11, 1), 70_000m);
        _movimientos.Vender(new DateOnly(2026, 11, 30), 30_000m);
        _movimientos.Vender(new DateOnly(2026, 12, 1), 20_000m);
        _movimientos.Gastar(new DateOnly(2026, 12, 31), 50_000m);

        var resumen = await _servicio.ObtenerAsync(Cancelacion);

        resumen.VendidoDelMes.ShouldBe(20_000m);
        resumen.GananciaDelMes.ShouldBe(-30_000m);
        resumen.GananciaDelMesAnterior.ShouldBe(100_000m);
    }

    [Fact]
    public async Task Obtener_SinMesAnterior_DejaNulaSuGanancia()
    {
        _movimientos.Vender(Hoy, 40_000m);

        (await _servicio.ObtenerAsync(Cancelacion)).GananciaDelMesAnterior.ShouldBeNull();
    }

    [Fact]
    public async Task Obtener_LoPorCobrarEsElDeLaCartera()
    {
        _cartera.Resultado = new ResultadoDeClientes([], 940_000m, 6, 2);

        var resumen = await _servicio.ObtenerAsync(Cancelacion);

        _cartera.Hoy.ShouldBe(Hoy);
        (resumen.PorCobrar, resumen.ClientesQueDeben, resumen.ClientesVencidos).ShouldBe((940_000m, 6, 2));
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    public async Task Obtener_DiceSiElNegocioYaVendioAlgunaVez(bool vendio, bool anulada, bool esperado)
    {
        if (vendio)
        {
            _movimientos.Vender(Hoy.AddYears(-1), 10_000m, anulada);
        }

        (await _servicio.ObtenerAsync(Cancelacion)).HayVentas.ShouldBe(esperado);
    }

    [Fact]
    public async Task Obtener_PorReponer_PrimeroLoAgotadoYLuegoLoMasBajo()
    {
        await AgregarAsync("Zapato casual", stock: 3, minimo: 5);
        await AgregarAsync("Gorra plana", stock: 1, minimo: 4);
        await AgregarAsync("Jean slim", stock: 2, minimo: 10);
        await AgregarAsync("Correa", stock: 0, minimo: null);
        await AgregarAsync("Bolso", stock: 0, minimo: 3);
        await AgregarAsync("En su mínimo", stock: 4, minimo: 4);
        await AgregarAsync("Con existencias", stock: 9, minimo: 4);
        await AgregarAsync("Sin mínimo", stock: 1, minimo: null);

        var resumen = await _servicio.ObtenerAsync(Cancelacion);

        resumen.PorReponer.Select(p => (p.Nombre, p.Stock, p.Minimo)).ShouldBe(
        [
            ("Bolso", 0, 3), ("Correa", 0, null), ("Jean slim", 2, 10), ("Gorra plana", 1, 4), ("Zapato casual", 3, 5),
            ("En su mínimo", 4, 4),
        ]);
    }

    private async Task AgregarAsync(string nombre, int stock, int? minimo)
    {
        var ahora = Hoy.ToDateTime(TimeOnly.MinValue);
        var producto = Producto.Crear(
            new DatosDeProducto(null, nombre, null, Money.De(1_000m), Money.De(2_000m), minimo), ahora).Valor;
        if (stock > 0)
        {
            producto.RegistrarStockInicial(stock, ahora);
        }

        await _productos.AgregarAsync(producto, null, Cancelacion);
    }

    // Las ventas y los gastos, vistos por las dos consultas como los entrega la base: anuladas en la lista, nunca en las sumas.
    private sealed class MovimientosFalsos : IConsultaDeBalance, IConsultaDeVentas
    {
        private readonly List<(DateOnly Dia, decimal Monto, bool Anulada)> _ventas = [];
        private readonly List<(DateOnly Dia, decimal Monto)> _gastos = [];

        public void Vender(DateOnly dia, decimal monto, bool anulada = false) => _ventas.Add((dia, monto, anulada));

        public void Gastar(DateOnly dia, decimal monto) => _gastos.Add((dia, monto));

        public Task<DatosDelPeriodo> CalcularAsync(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken)
        {
            var ventas = _ventas.Where(v => !v.Anulada && v.Dia >= desde && v.Dia <= hasta).ToList();
            decimal gastos = _gastos.Where(g => g.Dia >= desde && g.Dia <= hasta).Sum(g => g.Monto);
            var cero = Money.Cero;
            return Task.FromResult(new DatosDelPeriodo(
                new IndicadoresDeBalance(
                    Money.De(ventas.Sum(v => v.Monto)), cero, cero, Money.De(gastos), cero, cero, cero, cero, 0, cero, cero),
                [], [], [.. ventas.GroupBy(v => v.Dia).Select(g => new VentasDelDia(g.Key, g.Sum(v => v.Monto)))], []));
        }

        public Task<IndicadoresDeBalance> CalcularIndicadoresAsync(
            DateOnly desde, DateOnly hasta, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ResultadoDeVentas> BuscarAsync(FiltroVentas filtro, CancellationToken cancellationToken)
        {
            var ventas = _ventas.Where(v => v.Dia >= filtro.Desde && v.Dia <= filtro.Hasta).ToList();
            return Task.FromResult(new ResultadoDeVentas(
                [.. ventas.Select(v => new VentaResumen(
                    Guid.CreateVersion7(), 1, v.Dia.ToDateTime(TimeOnly.MinValue), null, "Tienda", CondicionDePago.Contado,
                    "Libreta", v.Monto, 0m, 0m, v.Anulada, []))],
                ventas.Where(v => !v.Anulada).Sum(v => v.Monto), 0m, 0));
        }

        public Task<bool> HayVentasAsync(CancellationToken cancellationToken) =>
            Task.FromResult(_ventas.Any(v => !v.Anulada));

        public Task<VentaDetalle?> ObtenerDetalleAsync(Guid id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class CarteraFalsa : IConsultaDeClientes
    {
        public ResultadoDeClientes Resultado { get; set; } = new([], 0m, 0, 0);

        public DateOnly? Hoy { get; private set; }

        public Task<ResultadoDeClientes> BuscarAsync(FiltroClientes filtro, DateOnly hoy, CancellationToken cancellationToken)
        {
            Hoy = hoy;
            return Task.FromResult(Resultado);
        }
    }

    private sealed class RelojFijo(DateOnly hoy) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => new(hoy.ToDateTime(new TimeOnly(9, 0)), TimeSpan.Zero);
    }
}
