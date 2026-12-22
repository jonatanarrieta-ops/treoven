using System.Globalization;
using Ledger.Application.Productos;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Ventas;
using Ledger.Domain.Common;
using Ledger.Domain.Ventas;

namespace Ledger.Desktop.Tests.Ventas;

public sealed class VerVentasViewModelTests
{
    private static readonly DateOnly FechaAcordada = new(2026, 12, 24);
    private static readonly DateTimeOffset Ahora = new(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(-5));
    private static readonly Guid VentaUno = Guid.CreateVersion7();
    private static readonly Guid VentaDos = Guid.CreateVersion7();
    private static readonly Guid PagoCinco = Guid.CreateVersion7();
    private static readonly Guid Tienda = Guid.CreateVersion7();
    private static readonly Guid Efectivo = Guid.CreateVersion7();
    private static readonly Guid Transferencia = Guid.CreateVersion7();

    private readonly ConsultaFalsa _consulta = new();
    private readonly VentasFalsas _ventas = new();
    private readonly CobrosFalsos _cobros = new();
    private readonly DialogosFalsos _dialogos = new();
    private readonly VentaPorAbrir _ventaPorAbrir = new();
    private readonly VerVentasViewModel _vm;

    public VerVentasViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var reloj = new RelojFijo(Ahora);
        var detalle = new DetalleVentaViewModel(_consulta, _ventas, _cobros, new ImagenesFalsas(), _dialogos, reloj);
        _vm = new VerVentasViewModel(_consulta, detalle, _ventaPorAbrir, reloj);
    }

    [Theory]
    [InlineData(Periodo.Hoy, "2026-12-15", "2026-12-15")]
    [InlineData(Periodo.UltimosSieteDias, "2026-12-09", "2026-12-15")]
    [InlineData(Periodo.EsteMes, "2026-12-01", "2026-12-31")]
    [InlineData(Periodo.MesAnterior, "2026-11-01", "2026-11-30")]
    [InlineData(Periodo.EsteAnio, "2026-01-01", "2026-12-31")]
    public void Periodos_SeResuelvenDesdeHoy(Periodo periodo, string desde, string hasta)
    {
        var (inicio, fin) = Periodos.Resolver(periodo, new DateOnly(2026, 12, 15), null, null);

        inicio.ShouldBe(DateOnly.Parse(desde, CultureInfo.InvariantCulture));
        fin.ShouldBe(DateOnly.Parse(hasta, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Periodos_TodoNoTieneLimites() =>
        Periodos.Resolver(Periodo.Todo, new DateOnly(2026, 12, 15), null, null).ShouldBe((null, null));

    [Fact]
    public async Task Cargar_BuscaEsteMesYMuestraElResumen()
    {
        await _vm.CargarAsync();

        _consulta.UltimoFiltro.ShouldBe(new FiltroVentas(string.Empty, null, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)));
        _vm.Ventas.Count.ShouldBe(2);
        _vm.TotalVendido.ShouldBe("$ 144.000");
        _vm.CantidadDeVentas.ShouldBe("2 ventas");
        _vm.PorCobrar.ShouldBe("$ 70.000");
        _vm.ClientesQueDeben.ShouldBe("1 cliente debe");
    }

    [Fact]
    public async Task CambiarEstadoYPeriodo_VuelveABuscar()
    {
        await _vm.CargarAsync();

        _vm.EstadoSeleccionado = _vm.Estados.Single(e => e.Estado == EstadoVenta.ConSaldo);
        _vm.PeriodoSeleccionado = _vm.OpcionesDePeriodo.Single(p => p.Periodo == Periodo.Todo);

        _consulta.UltimoFiltro.ShouldBe(new FiltroVentas(string.Empty, EstadoVenta.ConSaldo, null, null));
    }

    [Fact]
    public async Task ElegirVenta_CargaElDetalle()
    {
        await _vm.CargarAsync();

        _vm.VentaSeleccionada = _vm.Ventas[0];
        await Task.Yield();

        var detalle = _vm.Detalle;
        detalle.Titulo.ShouldBe("Venta N° 2");
        detalle.Lineas.Single().RutaImagen.ShouldBe("detalle/abc.jpg");
        detalle.Saldo.ShouldBe("$ 70.000");
        detalle.PuedeCobrar.ShouldBeTrue();
        detalle.AplicarComision.ShouldBeTrue();
        detalle.Comision.ShouldBe("10");
        detalle.Cliente.ShouldBe("Laura");
        detalle.MetodoAbono!.Nombre.ShouldBe("Efectivo");
        detalle.FechaAbono.ShouldBe(new DateTime(2026, 12, 15));
    }

    [Fact]
    public async Task RegistrarAbono_EnviaLosDatosRefrescaYAvisa()
    {
        await ElegirLaPrimeraAsync();
        var detalle = _vm.Detalle;
        detalle.MontoAbono = "20.000";
        detalle.MetodoAbono = detalle.MetodosPago[1];
        int busquedas = _consulta.Busquedas;

        await detalle.RegistrarAbonoCommand.ExecuteAsync(null);

        _cobros.Abono.ShouldBe((VentaDos, 20_000m, Transferencia, new DateOnly(2026, 12, 15)));
        detalle.Aviso.Mensaje.ShouldBe("Abono registrado.");
        _consulta.Busquedas.ShouldBe(busquedas + 1);
    }

    [Fact]
    public async Task RegistrarAbono_SinMonto_Avisa()
    {
        await ElegirLaPrimeraAsync();

        await _vm.Detalle.RegistrarAbonoCommand.ExecuteAsync(null);

        _vm.Detalle.Aviso.Mensaje.ShouldBe("Escriba cuánto abonó, por ejemplo 20.000.");
        _cobros.Abono.ShouldBeNull();
    }

    [Fact]
    public async Task AnularAbono_PideElMotivoYSiSeCancelaNoHaceNada()
    {
        await ElegirLaPrimeraAsync();
        var pago = _vm.Detalle.Pagos[0];

        await _vm.Detalle.AnularAbonoCommand.ExecuteAsync(pago);
        _cobros.AbonoAnulado.ShouldBeNull();

        _dialogos.TextoEscrito = "Se registró dos veces";
        await _vm.Detalle.AnularAbonoCommand.ExecuteAsync(pago);

        _cobros.AbonoAnulado.ShouldBe((VentaDos, PagoCinco, "Se registró dos veces"));
    }

    [Fact]
    public async Task CorregirComision_SinCasilla_EnviaNulo()
    {
        await ElegirLaPrimeraAsync();
        _vm.Detalle.AplicarComision = false;

        await _vm.Detalle.GuardarComisionCommand.ExecuteAsync(null);

        _ventas.ComisionCorregida.ShouldBe((VentaDos, (decimal?)null));
    }

    [Theory]
    [InlineData("7,5")]
    [InlineData("7.5")]
    public async Task CorregirComision_ConPuntoOConComa_EsElMismoDecimal(string escrita)
    {
        await ElegirLaPrimeraAsync();
        _vm.Detalle.Comision = escrita;

        await _vm.Detalle.GuardarComisionCommand.ExecuteAsync(null);

        _ventas.ComisionCorregida.ShouldBe((VentaDos, 7.5m));
    }

    [Fact]
    public async Task CorregirComision_MalEscrita_AvisaYNoGuarda()
    {
        await ElegirLaPrimeraAsync();
        _vm.Detalle.Comision = "1.000";

        await _vm.Detalle.GuardarComisionCommand.ExecuteAsync(null);

        _ventas.ComisionCorregida.ShouldBeNull();
        _vm.Detalle.Aviso.Mensaje.ShouldStartWith("Escriba el porcentaje");
    }

    [Fact]
    public async Task Anular_SinMotivo_AvisaSinPreguntar()
    {
        await ElegirLaPrimeraAsync();

        await _vm.Detalle.AnularCommand.ExecuteAsync(null);

        _vm.Detalle.Aviso.Mensaje.ShouldBe("Escriba el motivo de la anulación.");
        _dialogos.Preguntas.ShouldBe(0);
    }

    [Fact]
    public async Task Anular_ConAbonos_AvisaCuantoDevolverYAnula()
    {
        await ElegirLaPrimeraAsync();
        _vm.Detalle.MotivoAnulacion = "Devolvió el producto";

        await _vm.Detalle.AnularCommand.ExecuteAsync(null);

        _dialogos.UltimoMensaje!.ShouldContain("ya había pagado $ 26.000");
        _ventas.Anulada.ShouldBe((VentaDos, "Devolvió el producto"));
    }

    [Fact]
    public async Task ErrorDelServicio_SeMuestra()
    {
        await ElegirLaPrimeraAsync();
        _cobros.Error = "El abono no puede ser mayor que lo que se debe.";
        _vm.Detalle.MontoAbono = "999.000";

        await _vm.Detalle.RegistrarAbonoCommand.ExecuteAsync(null);

        _vm.Detalle.Aviso.Mensaje.ShouldBe(_cobros.Error);
    }

    [Fact]
    public async Task RegistrarAbono_ConLaTabla_ConservaLaVentaYElAviso()
    {
        TablaSimulada.Conectar(_vm.Ventas, () => _vm.VentaSeleccionada = null);
        await ElegirLaPrimeraAsync();
        _vm.Detalle.MontoAbono = "20.000";
        int detalles = _consulta.Detalles;

        await _vm.Detalle.RegistrarAbonoCommand.ExecuteAsync(null);

        _vm.VentaSeleccionada!.Id.ShouldBe(VentaDos);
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
    public async Task VentaPedida_SeEligeYCargaSuDetalleCuandoLlegaLaBusqueda()
    {
        TablaSimulada.Conectar(_vm.Ventas, () => _vm.VentaSeleccionada = null);
        _ventaPorAbrir.Pedir(VentaUno, 1);
        _consulta.Retener = true;

        var carga = _vm.CargarAsync();
        _vm.VentaSeleccionada.ShouldBeNull();
        _consulta.Responder(0, soloUna: false);
        await carga;

        _consulta.UltimoFiltro!.Texto.ShouldBe("#1");
        _vm.VentaSeleccionada!.Id.ShouldBe(VentaUno);
        _vm.Detalle.Venta!.Id.ShouldBe(VentaUno);
        _consulta.Detalles.ShouldBe(1);
    }

    [Fact]
    public async Task VentaAlContado_ConElPrimerPagoAnulado_MuestraElMetodoDelVigente()
    {
        _consulta.Pagos =
        [
            new PagoRegistrado(
                PagoCinco, new DateTime(2026, 12, 14, 9, 0, 0), 96_000m, "Efectivo", Efectivo, true, "Se registró mal"),
            new PagoRegistrado(
                Guid.CreateVersion7(), new DateTime(2026, 12, 14, 9, 5, 0), 96_000m, "Transferencia", Transferencia, false, null),
        ];

        await ElegirLaPrimeraAsync();

        _vm.Detalle.MetodoContado!.Nombre.ShouldBe("Transferencia");
    }

    [Fact]
    public async Task GuardarDatos_SinVentaElegida_NoHaceNiAvisaNada()
    {
        await _vm.CargarAsync();

        await _vm.Detalle.GuardarDatosCommand.ExecuteAsync(null);

        _vm.Detalle.Aviso.EstaVisible.ShouldBeFalse();
        _ventas.Editada.ShouldBeNull();
    }

    [Fact]
    public async Task GuardarDatos_ReenviaLaFechaAcordadaSinCambiarla()
    {
        await ElegirLaPrimeraAsync();

        await _vm.Detalle.GuardarDatosCommand.ExecuteAsync(null);

        _ventas.Editada!.FechaAcordada.ShouldBe(FechaAcordada);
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

    private async Task ElegirLaPrimeraAsync()
    {
        await _vm.CargarAsync();
        _vm.VentaSeleccionada = _vm.Ventas[0];
        await Task.Yield();
    }

    private sealed class ConsultaFalsa : IServicioDeConsultaDeVentas
    {
        public FiltroVentas? UltimoFiltro { get; private set; }

        private readonly List<TaskCompletionSource<ResultadoDeVentas>> _pendientes = [];

        public int Busquedas { get; private set; }

        public int Detalles { get; private set; }

        // Deja las búsquedas sin responder hasta llamar a Responder, para cruzarlas.
        public bool Retener { get; set; }

        public bool SinResultados { get; set; }

        public IReadOnlyList<PagoRegistrado> Pagos { get; set; } =
            [new PagoRegistrado(PagoCinco, new DateTime(2026, 12, 14, 9, 0, 0), 26_000m, "Efectivo", Efectivo, false, null)];

        public Task<ResultadoDeVentas> BuscarAsync(FiltroVentas filtro, CancellationToken cancellationToken = default)
        {
            UltimoFiltro = filtro;
            Busquedas++;
            if (Retener)
            {
                var pendiente = new TaskCompletionSource<ResultadoDeVentas>();
                _pendientes.Add(pendiente);
                return pendiente.Task;
            }

            return Task.FromResult(SinResultados ? new ResultadoDeVentas([], 0m, 0m, 0) : Resultado(soloUna: false));
        }

        public void Responder(int busqueda, bool soloUna) => _pendientes[busqueda].SetResult(Resultado(soloUna));

        public Task<VentaDetalle?> ObtenerDetalleAsync(Guid id, CancellationToken cancellationToken = default)
        {
            Detalles++;
            return Task.FromResult<VentaDetalle?>(new VentaDetalle(
                id, id == VentaUno ? 1 : 2, new DateTime(2026, 12, 14, 9, 0, 0), "Laura", null, "Tienda física", Tienda, CondicionDePago.Credito,
                96_000m, 10m, 9_600m, 70_000m, false, null, null,
                [new LineaVendida(Guid.CreateVersion7(), "Libreta larga", 2, 48_000m, "abc")],
                Pagos,
                FechaAcordada));
        }

        private static ResultadoDeVentas Resultado(bool soloUna)
        {
            List<VentaResumen> ventas =
            [
                new VentaResumen(VentaDos, 2, new DateTime(2026, 12, 14, 9, 0, 0), "Laura", "Tienda física", CondicionDePago.Credito,
                    "2 × Libreta larga", 96_000m, 9_600m, 70_000m, false),
                new VentaResumen(VentaUno, 1, new DateTime(2026, 12, 10, 9, 0, 0), null, "WhatsApp", CondicionDePago.Contado,
                    "1 × Termo", 48_000m, 0m, 0m, false),
            ];
            return soloUna ? new ResultadoDeVentas(ventas[..1], 96_000m, 70_000m, 1) : new ResultadoDeVentas(ventas, 144_000m, 70_000m, 1);
        }
    }

    private sealed class VentasFalsas : IServicioDeVentas
    {
        public (Guid, decimal?)? ComisionCorregida { get; private set; }

        public (Guid, string?)? Anulada { get; private set; }

        public Task<OpcionesDeVenta> ObtenerOpcionesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new OpcionesDeVenta(
                [new CanalResumen(Tienda, "Tienda física", false)],
                [new OpcionDeLista(Efectivo, "Efectivo"), new OpcionDeLista(Transferencia, "Transferencia")],
                [new ClienteResumen(Guid.CreateVersion7(), "Laura", null)]));

        public Task<Resultado<VentaRegistrada>> RegistrarAsync(NuevaVenta datos, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Resultado> AnularAsync(Guid id, string? motivo, CancellationToken cancellationToken = default)
        {
            Anulada = (id, motivo);
            return Task.FromResult(Resultado.Exito());
        }

        public Task<Resultado> CorregirComisionAsync(Guid id, decimal? porcentaje, CancellationToken cancellationToken = default)
        {
            ComisionCorregida = (id, porcentaje);
            return Task.FromResult(Resultado.Exito());
        }

        public DatosDeVentaEditados? Editada { get; private set; }

        public Task<Resultado> EditarAsync(Guid id, DatosDeVentaEditados datos, CancellationToken cancellationToken = default)
        {
            Editada = datos;
            return Task.FromResult(Resultado.Exito());
        }
    }

    private sealed class CobrosFalsos : IServicioDeCobros
    {
        public (Guid, decimal, Guid, DateOnly)? Abono { get; private set; }

        public (Guid, Guid, string?)? AbonoAnulado { get; private set; }

        public string? Error { get; set; }

        public Task<Resultado> RegistrarAbonoAsync(
            Guid ventaId, decimal monto, Guid metodoPagoId, DateOnly fecha, CancellationToken cancellationToken = default)
        {
            if (Error is not null)
            {
                return Task.FromResult(Resultado.Fallo(Error));
            }

            Abono = (ventaId, monto, metodoPagoId, fecha);
            return Task.FromResult(Resultado.Exito());
        }

        public Task<Resultado> SaldarAsync(Guid ventaId, Guid metodoPagoId, DateOnly fecha, CancellationToken cancellationToken = default) =>
            Task.FromResult(Resultado.Exito());

        public Task<Resultado> AnularAbonoAsync(Guid ventaId, Guid pagoId, string? motivo, CancellationToken cancellationToken = default)
        {
            AbonoAnulado = (ventaId, pagoId, motivo);
            return Task.FromResult(Resultado.Exito());
        }
    }

    private sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
    {
        private static readonly TimeZoneInfo Colombia =
            TimeZoneInfo.CreateCustomTimeZone("Colombia", TimeSpan.FromHours(-5), "Colombia", "Colombia");

        public override TimeZoneInfo LocalTimeZone => Colombia;

        public override DateTimeOffset GetUtcNow() => ahora.ToUniversalTime();
    }

    private sealed class ImagenesFalsas : IAlmacenDeImagenes
    {
        public Task<Resultado<string>> GuardarAsync(string rutaOrigen, CancellationToken cancellationToken) => throw new NotSupportedException();

        public void Eliminar(string imagenId) => throw new NotSupportedException();

        public string RutaDetalle(string imagenId) => $"detalle/{imagenId}.jpg";

        public string RutaMiniatura(string imagenId) => $"miniaturas/{imagenId}.jpg";
    }
}
