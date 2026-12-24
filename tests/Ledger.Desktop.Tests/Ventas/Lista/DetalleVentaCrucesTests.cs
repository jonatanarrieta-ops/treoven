using System.Globalization;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Ventas;
using Ledger.Desktop.Ventas.Lista;
using Ledger.Domain.Common;
using static Ledger.Desktop.Tests.Ventas.Lista.DatosDeVentas;

namespace Ledger.Desktop.Tests.Ventas.Lista;

// Se elige otra venta mientras algo sigue pendiente: lo que se hace va siempre a la venta que se veía al hacerlo.
public sealed class DetalleVentaCrucesTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(-5));

    // Si la acción volviera a leer la venta que ya no se ve, esperaría para siempre.
    private static readonly TimeSpan Limite = TimeSpan.FromSeconds(5);

    private readonly ConsultaFalsa _consulta = new();
    private readonly VentasFalsas _ventas = new();
    private readonly CobrosFalsos _cobros = new();
    private readonly DialogosFalsos _dialogos = new() { TextoEscrito = "Se registró dos veces" };
    private readonly VentasViewModel _vm;

    public DetalleVentaCrucesTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var reloj = new RelojFijo(Ahora);
        var detalle = new DetalleVentaViewModel(
            _consulta, _ventas, _cobros, new ImagenesFalsas(), _dialogos, new RecibosFalsos().ViewModel(), reloj);
        _vm = new VentasViewModel(_consulta, detalle, new VentaPorAbrir(), new ImagenesFalsas(), reloj);
        TablaSimulada.Conectar(_vm.Ventas, () => _vm.VentaSeleccionada = null);
    }

    [Fact]
    public async Task CargasCruzadas_QuedaLaUltimaVentaElegida()
    {
        await _vm.CargarAsync();
        _consulta.RetenerDetalles = true;

        Elegir(VentaDos);
        Elegir(VentaUno);
        _consulta.ResponderDetalle(1);
        _consulta.ResponderDetalle(0);

        _vm.Detalle.Venta!.Id.ShouldBe(VentaUno);
    }

    [Fact]
    public async Task VolverALaVentaQueSeVeia_IgnoraLaOtraQueLlegaTarde()
    {
        await _vm.CargarAsync();
        Elegir(VentaDos);
        _consulta.RetenerDetalles = true;

        Elegir(VentaUno);
        Elegir(VentaDos);
        _consulta.ResponderDetalle(0);

        _vm.Detalle.Venta!.Id.ShouldBe(VentaDos);
    }

    [Fact]
    public async Task SoltarLaEleccion_IgnoraLaVentaQueLlegaTarde()
    {
        await _vm.CargarAsync();
        _consulta.RetenerDetalles = true;

        Elegir(VentaDos);
        _vm.VentaSeleccionada = null;
        _consulta.ResponderDetalle(0);

        _vm.Detalle.Venta.ShouldBeNull();
    }

    [Fact]
    public async Task Abono_MientrasSeLeeOtraVenta_VaALaQueSeVe()
    {
        await _vm.CargarAsync();
        Elegir(VentaDos);
        _consulta.RetenerDetalles = true;
        Elegir(VentaUno);
        _vm.Detalle.Formularios.Abono.Monto = "20.000";

        await _vm.Detalle.RegistrarAbonoCommand.ExecuteAsync(null).WaitAsync(Limite, TestContext.Current.CancellationToken);

        _cobros.Abono!.Value.Item1.ShouldBe(VentaDos);
        _consulta.ResponderDetalle(0);
        _vm.Detalle.Venta!.Id.ShouldBe(VentaUno);
        _vm.Detalle.Aviso.Mensaje.ShouldBe("Venta N° 2: Abono registrado.");
        _vm.Detalle.Aviso.EstaVisible.ShouldBeTrue();
    }

    [Theory]
    [InlineData("abono")]
    [InlineData("saldar")]
    [InlineData("anular abono")]
    [InlineData("comisión")]
    [InlineData("datos")]
    [InlineData("anular")]
    public async Task ElegirOtra_ConUnaAccionPendiente_NoCambiaDeVentaNiVuelveALaAnterior(string cual)
    {
        await _vm.CargarAsync();
        Elegir(VentaDos);
        var servicio = new TaskCompletionSource<Resultado>();
        _cobros.Pendiente = _ventas.Pendiente = servicio;

        var accion = Hacer(cual);
        Elegir(VentaUno);
        servicio.SetResult(Resultado.Exito());
        await accion;

        Afectada(cual).ShouldBe(VentaDos);
        _vm.Detalle.Venta!.Id.ShouldBe(VentaUno);
        _vm.VentaSeleccionada!.Venta.Id.ShouldBe(VentaUno);
        _vm.Detalle.Aviso.Mensaje.ShouldStartWith("Venta N° 2: ");
    }

    [Theory]
    [InlineData("anular abono")]
    [InlineData("anular")]
    public async Task ElegirOtra_ConLaPreguntaAbierta_AplicaLoEscritoALaPrimera(string cual)
    {
        await _vm.CargarAsync();
        Elegir(VentaDos);
        _dialogos.AlPreguntar = () => Elegir(VentaUno);

        await Hacer(cual);

        Afectada(cual).ShouldBe(VentaDos);
        (_ventas.Anulada?.Item2 ?? _cobros.AbonoAnulado?.Item3).ShouldBe("Se registró dos veces");
        _vm.Detalle.Venta!.Id.ShouldBe(VentaUno);
    }

    [Fact]
    public async Task ErrorDeUnaVentaQueYaNoSeVe_DiceDeCualEs()
    {
        await _vm.CargarAsync();
        Elegir(VentaDos);
        _cobros.Pendiente = new TaskCompletionSource<Resultado>();

        var accion = Hacer("abono");
        Elegir(VentaUno);
        _cobros.Pendiente.SetResult(Resultado.Fallo("Esta venta ya está pagada."));
        await accion;

        _vm.Detalle.Aviso.Mensaje.ShouldBe("Venta N° 2: Esta venta ya está pagada.");
    }

    private void Elegir(Guid venta) => _vm.VentaSeleccionada = _vm.Ventas.Single(f => f.Venta.Id == venta);

    private Task Hacer(string accion)
    {
        var detalle = _vm.Detalle;
        detalle.Formularios.Abono.Monto = "20.000";
        detalle.Formularios.MotivoAnulacion = "Se registró dos veces";
        return accion switch
        {
            "abono" => detalle.RegistrarAbonoCommand.ExecuteAsync(null),
            "saldar" => detalle.SaldarCommand.ExecuteAsync(null),
            "anular abono" => detalle.AnularAbonoCommand.ExecuteAsync(_consulta.Pagos[0]),
            "comisión" => detalle.GuardarComisionCommand.ExecuteAsync(null),
            "datos" => detalle.GuardarDatosCommand.ExecuteAsync(null),
            _ => detalle.AnularCommand.ExecuteAsync(null),
        };
    }

    private Guid? Afectada(string accion) => accion switch
    {
        "abono" => _cobros.Abono?.Item1,
        "saldar" => _cobros.Saldada,
        "anular abono" => _cobros.AbonoAnulado?.Item1,
        "comisión" => _ventas.ComisionCorregida?.Item1,
        "datos" => _ventas.VentaEditada,
        _ => _ventas.Anulada?.Item1,
    };
}
