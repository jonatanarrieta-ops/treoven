using System.Collections.Specialized;
using System.Globalization;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Ventas;
using Ledger.Desktop.Ventas.Lista;
using static Ledger.Desktop.Tests.Ventas.Lista.DatosDeVentas;

namespace Ledger.Desktop.Tests.Ventas.Lista;

public sealed class VentasViewModelTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(-5));

    private readonly ConsultaFalsa _consulta = new();
    private readonly VentasFalsas _ventas = new();
    private readonly CobrosFalsos _cobros = new();
    private readonly DialogosFalsos _dialogos = new();
    private readonly VentaPorAbrir _ventaPorAbrir = new();
    private readonly VentasViewModel _vm;

    public VentasViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var reloj = new RelojFijo(Ahora);
        var detalle = new DetalleVentaViewModel(
            _consulta, _ventas, _cobros, new ImagenesFalsas(), _dialogos, new RecibosFalsos().ViewModel(), reloj);
        _vm = new VentasViewModel(_consulta, detalle, _ventaPorAbrir, new ImagenesFalsas(), reloj);
    }

    [Fact]
    public async Task Cargar_BuscaEsteMesYMuestraElResumen()
    {
        await _vm.CargarAsync();

        _consulta.UltimoFiltro.ShouldBe(new FiltroVentas(string.Empty, null, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)));
        _vm.Ventas.Count.ShouldBe(2);
        _vm.Resumen.ShouldBe("2 ventas por $ 144.000. Por cobrar: $ 70.000");
    }

    [Fact]
    public async Task Cargar_CambiaTodasLasFilasConUnSoloAviso()
    {
        await _vm.CargarAsync();
        var anteriores = _vm.Ventas.ToList();
        var avisos = new List<NotifyCollectionChangedAction>();
        _vm.Ventas.CollectionChanged += (_, e) => avisos.Add(e.Action);
        _consulta.Ventas = [Venta(new DateTime(2026, 12, 15, 9, 0, 0), 30_000m), .. _consulta.Ventas];

        await _vm.CargarAsync();

        avisos.ShouldBe([NotifyCollectionChangedAction.Reset]);
        _vm.Ventas.Count.ShouldBe(3);
        _vm.Ventas.ShouldNotContain(f => anteriores.Any(a => ReferenceEquals(a, f)));
    }

    [Fact]
    public async Task Cargar_AgrupaPorDiaConSuTotal()
    {
        _consulta.Ventas =
        [
            Venta(new DateTime(2026, 12, 15, 15, 10, 0), 112_000m),
            Venta(new DateTime(2026, 12, 15, 9, 0, 0), 178_000m),
            Venta(new DateTime(2026, 12, 14, 18, 5, 0), 1_276_000m),
            Venta(new DateTime(2026, 12, 14, 16, 40, 0), 85_000m, anulada: true),
            Venta(new DateTime(2026, 12, 9, 8, 0, 0), 30_000m),
        ];

        await _vm.CargarAsync();

        _vm.Ventas.Select(f => f.Dia).Distinct().ShouldBe(
        [
            new DiaDeVentas(new DateOnly(2026, 12, 15), "Hoy, martes 15", "$ 290.000"),
            new DiaDeVentas(new DateOnly(2026, 12, 14), "Ayer, lunes 14", "$ 1.276.000"),
            new DiaDeVentas(new DateOnly(2026, 12, 9), "Miércoles 9 de diciembre", "$ 30.000"),
        ]);
        _vm.Ventas.Count(f => f.Dia.Titulo.StartsWith("Ayer", StringComparison.Ordinal)).ShouldBe(2);
    }

    [Fact]
    public async Task Dia_SoloConAnuladas_NoMuestraTotal()
    {
        _consulta.Ventas = [Venta(new DateTime(2026, 12, 15, 9, 0, 0), 85_000m, anulada: true)];
        _consulta.PorCobrar = 0m;

        await _vm.CargarAsync();

        _vm.Ventas.Single().Dia.Total.ShouldBeNull();
        _vm.Resumen.ShouldBe("1 venta anulada. Por cobrar: $ 0");
    }

    [Fact]
    public async Task VentaSinCliente_DiceClienteDeMostrador()
    {
        await _vm.CargarAsync();

        _vm.Ventas.Select(f => f.Cliente).ShouldBe(["Laura", "Cliente de mostrador"]);
    }

    [Fact]
    public async Task Fila_LlevaLosProductosLaHoraYLasFotos()
    {
        await _vm.CargarAsync();

        var fila = _vm.Ventas[0];
        fila.Detalle.ShouldBe("Libreta larga × 2 · 9:00 a.\u00a0m.");
        fila.Hora.ShouldBe("9:00 a.\u00a0m.");
        fila.Lectura.ShouldBe("Laura, Libreta larga × 2 · 9:00 a.\u00a0m., $ 96.000, debe");
        fila.Fotos.ShouldBe([new FotoDeMuestra("Libreta larga", "miniaturas/abc.jpg")]);
        _vm.Ventas[1].Fotos.ShouldBe([new FotoDeMuestra("Termo", null)]);
    }

    [Fact]
    public async Task Cargar_NoEligeNingunaVenta()
    {
        await _vm.CargarAsync();

        _vm.VentaSeleccionada.ShouldBeNull();
        _vm.Detalle.HayVenta.ShouldBeFalse();
        _consulta.Detalles.ShouldBe(0);
    }

    [Theory]
    [InlineData(14, 1_284_000, "14 ventas por $ 1.284.000. Por cobrar: $ 940.000")]
    [InlineData(1, 85_000, "1 venta por $ 85.000. Por cobrar: $ 940.000")]
    [InlineData(0, 0, "Ninguna venta. Por cobrar: $ 940.000")]
    public async Task Resumen_EnElSubtitulo(int cantidad, int vendido, string esperado)
    {
        _consulta.Ventas = [.. Enumerable.Range(0, cantidad).Select(_ => Venta(new DateTime(2026, 12, 15), 1m))];
        _consulta.TotalVendido = vendido;
        _consulta.PorCobrar = 940_000m;

        await _vm.CargarAsync();

        _vm.Resumen.ShouldBe(esperado);
    }

    [Fact]
    public async Task Resumen_ConCentavos_VaEnPesosEnteros()
    {
        _consulta.TotalVendido = 144_000.50m;
        _consulta.PorCobrar = 70_000.40m;

        await _vm.CargarAsync();

        _vm.Resumen.ShouldBe("2 ventas por $ 144.001. Por cobrar: $ 70.000");
    }

    [Fact]
    public async Task ElegirUnFiltro_DesmarcaElAnteriorYBuscaUnaVez()
    {
        await _vm.CargarAsync();
        _vm.Estados.Where(e => e.EsElegida).Select(e => e.Nombre).ShouldBe(["Todas"]);
        int busquedas = _consulta.Busquedas;

        _vm.Estados[1].EsElegida = true;

        _vm.Estados.Where(e => e.EsElegida).Select(e => e.Nombre).ShouldBe(["Deben"]);
        _consulta.UltimoFiltro!.Estado.ShouldBe(EstadoVenta.ConSaldo);
        _consulta.Busquedas.ShouldBe(busquedas + 1);
    }

    [Fact]
    public async Task PeriodoQueSeSuelta_NoVuelveABuscar()
    {
        await _vm.CargarAsync();
        int busquedas = _consulta.Busquedas;

        _vm.Fechas.Seleccionado = null;

        _consulta.Busquedas.ShouldBe(busquedas);
    }

    [Fact]
    public async Task CambiarEstadoYPeriodo_VuelveABuscar()
    {
        await _vm.CargarAsync();

        _vm.EstadoSeleccionado = _vm.Estados.Single(e => e.Valor == EstadoVenta.ConSaldo);
        _vm.Fechas.Seleccionado = _vm.Fechas.Opciones.Single(p => p.Periodo == Periodo.Todo);

        _consulta.UltimoFiltro.ShouldBe(new FiltroVentas(string.Empty, EstadoVenta.ConSaldo, null, null));
    }

    [Fact]
    public async Task RegistrarAbono_ConLaTabla_ConservaLaVentaYElAviso()
    {
        TablaSimulada.Conectar(_vm.Ventas, () => _vm.VentaSeleccionada = null);
        await ElegirLaPrimeraAsync();
        _vm.Detalle.Formularios.Abono.Monto = "20.000";
        int detalles = _consulta.Detalles;

        await _vm.Detalle.RegistrarAbonoCommand.ExecuteAsync(null);

        _vm.VentaSeleccionada!.Venta.Id.ShouldBe(VentaDos);
        _vm.Detalle.Venta!.Id.ShouldBe(VentaDos);
        _vm.Detalle.Aviso.Mensaje.ShouldBe("Abono registrado.");
        _consulta.Detalles.ShouldBe(detalles + 1);
    }

    [Fact]
    public async Task Buscar_UnaRespuestaViejaQueLlegaTarde_NoReemplazaLaNueva()
    {
        await _vm.CargarAsync();
        _consulta.Retener = true;

        _vm.EstadoSeleccionado = _vm.Estados[1];
        _vm.EstadoSeleccionado = _vm.Estados[2];
        _consulta.Responder(1, soloUna: true);
        _consulta.Responder(0, soloUna: false);
        await Task.Yield();

        _vm.Ventas.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Resumen_DeUnaBusquedaVieja_NoReemplazaElDeLaNueva()
    {
        await ElegirLaPrimeraAsync();
        _consulta.RetenerDetalles = true;
        _ventaPorAbrir.Pedir(VentaUno, 1);
        var vieja = _vm.CargarAsync();
        _consulta.TotalVendido = 999_000m;

        _ = _vm.CargarAsync();
        _consulta.ResponderDetalle(0);
        await vieja;

        _vm.Resumen.ShouldBe("2 ventas por $ 999.000. Por cobrar: $ 70.000");
    }

    [Fact]
    public async Task VentaPedida_SeEligeYCargaSuDetalleCuandoLlegaLaBusqueda()
    {
        TablaSimulada.Conectar(_vm.Ventas, () => _vm.VentaSeleccionada = null);
        _ventaPorAbrir.Pedir(VentaUno, 1);
        _consulta.Retener = true;

        var carga = _vm.CargarAsync();
        _vm.VentaSeleccionada.ShouldBeNull();
        _consulta.Responder(0, soloUna: false);
        await carga;

        _consulta.UltimoFiltro.ShouldBe(new FiltroVentas("#1"));
        _vm.VentaSeleccionada!.Venta.Id.ShouldBe(VentaUno);
        _vm.Detalle.Venta!.Id.ShouldBe(VentaUno);
        _consulta.Detalles.ShouldBe(1);
    }

    [Theory]
    [InlineData(false, "Todavía no hay ventas. Registre la primera en Vender.")]
    [InlineData(true, "No hay ventas con estos filtros.")]
    public async Task SinResultados_DiceElMotivo(bool hayVentas, string mensaje)
    {
        _consulta.SinResultados = true;
        _consulta.HayVentas = hayVentas;

        await _vm.CargarAsync();

        _vm.SinResultados.ShouldBeTrue();
        _vm.MensajeVacio.ShouldBe(mensaje);
    }

    [Fact]
    public async Task VentaQueSaleDelFiltro_CierraElDetalle()
    {
        TablaSimulada.Conectar(_vm.Ventas, () => _vm.VentaSeleccionada = null);
        await ElegirLaPrimeraAsync();
        _consulta.SinResultados = true;

        _vm.EstadoSeleccionado = _vm.Estados[3];
        await Task.Yield();

        _vm.Detalle.Venta.ShouldBeNull();
    }

    [Theory]
    [InlineData(1, 0, "Venta saldada: ya no debe nada. El recibo está en Todas.")]
    [InlineData(0, 0, "Venta saldada: ya no debe nada.")]
    [InlineData(1, 50_000, "Venta saldada: ya no debe nada.")]
    public async Task Saldar_ConElFiltroDeben_DiceDondeEstaElRecibo(int filtro, int saldo, string aviso)
    {
        TablaSimulada.Conectar(_vm.Ventas, () => _vm.VentaSeleccionada = null);
        await ElegirLaPrimeraAsync();
        _vm.EstadoSeleccionado = _vm.Estados[filtro];
        _consulta.AlLeer = v => v with { Saldo = saldo };
        _consulta.SinResultados = saldo == 0;

        await _vm.Detalle.SaldarCommand.ExecuteAsync(null);

        _vm.Detalle.HayVenta.ShouldBe(saldo > 0);
        _vm.Detalle.Aviso.EstaVisible.ShouldBeTrue();
        _vm.Detalle.Aviso.Mensaje.ShouldBe(aviso);
    }

    private async Task ElegirLaPrimeraAsync()
    {
        await _vm.CargarAsync();
        _vm.VentaSeleccionada = _vm.Ventas[0];
        await Task.Yield();
    }
}
