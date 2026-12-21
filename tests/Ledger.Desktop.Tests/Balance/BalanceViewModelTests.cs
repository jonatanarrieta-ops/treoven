using System.Globalization;
using Ledger.Application.Balance;
using Ledger.Desktop.Balance;
using Ledger.Desktop.Common;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Domain.Balance;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Tests.Balance;

public sealed class BalanceViewModelTests
{
    private readonly BalanceFalso _servicio = new();
    private readonly DialogosFalsos _dialogos = new();
    private readonly BalanceViewModel _vm;

    public BalanceViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _vm = new BalanceViewModel(_servicio, _dialogos, new RelojFijo(new DateTime(2026, 12, 15)));
    }

    [Theory]
    [InlineData("2026-12-01", "2026-12-31", "1 al 31 de diciembre de 2026")]
    [InlineData("2026-11-28", "2026-12-04", "28 de noviembre al 4 de diciembre de 2026")]
    [InlineData("2025-12-20", "2026-01-10", "20 de diciembre de 2025 al 10 de enero de 2026")]
    [InlineData("2026-12-05", "2026-12-05", "5 de diciembre de 2026")]
    public void Rango_SeEscribeComoSeDice(string desde, string hasta, string esperado) =>
        BalanceViewModel.Rango(DateOnly.Parse(desde, CultureInfo.InvariantCulture), DateOnly.Parse(hasta, CultureInfo.InvariantCulture))
            .ShouldBe(esperado);

    [Fact]
    public void VentasEnElTiempo_UnMesVaDiaPorDiaConCeros()
    {
        var barras = Graficas.VentasEnElTiempo(
            [new VentasDelDia(new DateOnly(2026, 12, 3), 100m), new VentasDelDia(new DateOnly(2026, 12, 4), 50m)],
            new DateOnly(2026, 12, 1),
            new DateOnly(2026, 12, 31));

        barras.Count.ShouldBe(31);
        barras[2].Alto.ShouldBe(Graficas.AltoMaximo);
        barras[3].Alto.ShouldBe(Graficas.AltoMaximo / 2);
        barras[0].Etiqueta.ShouldBe("1");
        barras[1].Etiqueta.ShouldBeEmpty();
        barras[4].Etiqueta.ShouldBe("5");
    }

    [Fact]
    public void VentasEnElTiempo_UnRangoLargoSeAgrupaPorMes()
    {
        var barras = Graficas.VentasEnElTiempo(
            [new VentasDelDia(new DateOnly(2026, 1, 3), 100m), new VentasDelDia(new DateOnly(2026, 1, 9), 50m), new VentasDelDia(new DateOnly(2026, 3, 1), 30m)],
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 12, 31));

        barras.Count.ShouldBe(12);
        barras.Take(3).Select(b => b.Valor).ShouldBe(["$ 150", "$ 0", "$ 30"]);
    }

    [Fact]
    public void VentasEnElTiempo_UnRangoDeDosAnosLlevaElAnoEnCadaMes()
    {
        var barras = Graficas.VentasEnElTiempo(
            [new VentasDelDia(new DateOnly(2026, 1, 3), 100m)],
            new DateOnly(2025, 11, 15),
            new DateOnly(2026, 2, 10));

        barras.Count.ShouldBe(4);
        barras[0].Etiqueta.ShouldStartWith("nov");
        barras[0].Etiqueta.ShouldEndWith("25");
        barras[2].Etiqueta.ShouldEndWith("26");
        barras[2].Valor.ShouldBe("$ 100");
    }

    [Fact]
    public void Comparacion_MarcaLasPerdidas()
    {
        var barras = Graficas.Comparacion(actual: -50m, anterior: 100m);

        barras[0].ShouldSatisfyAllConditions(b => b.Alto.ShouldBe(Graficas.AltoMaximo), b => b.Negativa.ShouldBeFalse());
        barras[1].ShouldSatisfyAllConditions(b => b.Alto.ShouldBe(Graficas.AltoMaximo / 2), b => b.Negativa.ShouldBeTrue());
    }

    [Fact]
    public async Task Cargar_CalculaEsteMesYMuestraElResultado()
    {
        await _vm.CargarAsync();

        _servicio.Calculado.ShouldBe((new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)));
        _vm.TextoPeriodo.ShouldBe("1 al 31 de diciembre de 2026");
        _vm.UtilidadNeta.ShouldBe("$ 220.000");
        _vm.EsGanancia.ShouldBeTrue();
        _vm.TextoComparacion.ShouldBe("$ 20.000 más que del 1 al 30 de noviembre de 2026");
        _vm.PorcentajePresencial.ShouldBe("75 %");
        _vm.PorcentajeVirtual.ShouldBe("25 %");
        _vm.UnidadesEnStock.ShouldBe("40 unidades");
        _vm.DineroPorMetodo.Single().ShouldBe(new LineaDeDinero("Efectivo", "$ 800.000"));
        _vm.OpcionesDePeriodo.ShouldNotContain(p => p.Periodo == Ledger.Desktop.Common.Periodo.Todo);
    }

    [Fact]
    public async Task CarteraEInventario_DicenAQueFechaSonYElPrecioDeVentaSoloSeVeHoy()
    {
        await _vm.CargarAsync();

        _vm.CabeceraPorCobrar.ShouldBe("Por cobrar hoy");
        _vm.CabeceraInventario.ShouldBe("Inventario hoy");
        _vm.MuestraPrecioDeVenta.ShouldBeTrue();

        _vm.PeriodoSeleccionado = _vm.OpcionesDePeriodo.First(p => p.Periodo == Ledger.Desktop.Common.Periodo.MesAnterior);

        _servicio.Calculado.ShouldBe((new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)));
        _vm.CabeceraPorCobrar.ShouldStartWith("Por cobrar al 30 nov");
        _vm.CabeceraInventario.ShouldEndWith("2026");
        _vm.MuestraPrecioDeVenta.ShouldBeFalse();
    }

    [Fact]
    public async Task SinDatosDelPeriodoAnterior_LoDiceYNoMuestraLaComparacion()
    {
        _servicio.AnteriorTieneDatos = false;

        await _vm.CargarAsync();

        _vm.TextoComparacion.ShouldBe("No hay ventas ni gastos del 1 al 30 de noviembre de 2026 para comparar.");
        _vm.Comparacion.ShouldBeEmpty();
    }

    [Fact]
    public async Task Guardar_MarcaComoGuardadoYRecargaElHistorial()
    {
        await _vm.CargarAsync();

        await _vm.GuardarCommand.ExecuteAsync(null);

        _servicio.Guardado.ShouldBe((new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)));
        _vm.YaGuardado.ShouldBeTrue();
        _vm.TextoGuardar.ShouldBe("Balance guardado");
        _vm.Guardados.Count.ShouldBe(1);
    }

    [Fact]
    public async Task EliminarGuardado_PideConfirmacion()
    {
        await _vm.CargarAsync();
        await _vm.GuardarCommand.ExecuteAsync(null);
        _dialogos.Confirmar = false;

        await _vm.EliminarGuardadoCommand.ExecuteAsync(_vm.Guardados[0]);

        _servicio.Eliminado.ShouldBeNull();
    }

    [Fact]
    public async Task CambiarPeriodo_UnCalculoViejoQueLlegaTarde_NoReemplazaAlNuevo()
    {
        await _vm.CargarAsync();
        _servicio.Retener = true;

        _vm.PeriodoSeleccionado = _vm.OpcionesDePeriodo.Single(p => p.Periodo == Periodo.MesAnterior);
        _vm.PeriodoSeleccionado = _vm.OpcionesDePeriodo.Single(p => p.Periodo == Periodo.Hoy);
        _servicio.Responder(1);
        _servicio.Responder(0);

        _vm.TextoPeriodo.ShouldBe("15 de diciembre de 2026");
    }

    private sealed class BalanceFalso : IServicioDeBalance
    {
        private readonly List<BalanceResumen> _guardados = [];
        private readonly List<(TaskCompletionSource<BalanceDelPeriodo> Tarea, DateOnly Desde, DateOnly Hasta)> _pendientes = [];

        // Deja los cálculos sin responder hasta llamar a Responder, para cruzarlos.
        public bool Retener { get; set; }

        public void Responder(int calculo)
        {
            var (tarea, desde, hasta) = _pendientes[calculo];
            tarea.SetResult(Crear(desde, hasta));
        }

        public (DateOnly, DateOnly)? Calculado { get; private set; }

        public (DateOnly, DateOnly)? Guardado { get; private set; }

        public Guid? Eliminado { get; private set; }

        public bool AnteriorTieneDatos { get; set; } = true;

        public Task<BalanceDelPeriodo> CalcularAsync(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken = default)
        {
            Calculado = (desde, hasta);
            if (!Retener)
            {
                return Task.FromResult(Crear(desde, hasta));
            }

            var pendiente = new TaskCompletionSource<BalanceDelPeriodo>();
            _pendientes.Add((pendiente, desde, hasta));
            return pendiente.Task;
        }

        private BalanceDelPeriodo Crear(DateOnly desde, DateOnly hasta)
        {
            var indicadores = new IndicadoresDeBalance(
                Money.De(1_000_000m), Money.De(50_000m), Money.De(300_000m), Money.De(400_000m), Money.De(30_000m),
                Money.De(900_000m), Money.De(800_000m), Money.De(200_000m), 40, Money.De(500_000m), Money.De(1_400_000m));
            var datos = new DatosDelPeriodo(
                indicadores,
                [new MontoPorEtiqueta("Efectivo", 800_000m)],
                [new VentasPorCanal("Tienda física", false, 750_000m), new VentasPorCanal("WhatsApp", true, 250_000m)],
                [new VentasDelDia(new DateOnly(2026, 12, 3), 1_000_000m)],
                [new MontoPorEtiqueta("Libretas", 1_000_000m)]);
            return new BalanceDelPeriodo(
                desde, hasta, datos, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), 200_000m, AnteriorTieneDatos,
                _guardados.Any(g => g.Desde == desde && g.Hasta == hasta));
        }

        public Task<Resultado> GuardarAsync(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken = default)
        {
            Guardado = (desde, hasta);
            _guardados.Add(new BalanceResumen(Guid.CreateVersion7(), desde, hasta, DateTime.Now, 1_000_000m, 220_000m));
            return Task.FromResult(Resultado.Exito());
        }

        public Task<IReadOnlyList<BalanceResumen>> ListarGuardadosAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<BalanceResumen>>([.. _guardados]);

        public Task<Resultado> EliminarGuardadoAsync(Guid id, CancellationToken cancellationToken = default)
        {
            Eliminado = id;
            return Task.FromResult(Resultado.Exito());
        }
    }

    private sealed class RelojFijo(DateTime ahora) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => new(ahora, TimeSpan.Zero);
    }
}
