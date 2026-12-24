using System.Globalization;
using Ledger.Application.Ventas;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Ventas;
using Ledger.Desktop.Ventas.Lista;
using static Ledger.Desktop.Tests.Ventas.Lista.DatosDeVentas;

namespace Ledger.Desktop.Tests.Ventas.Lista;

public sealed class DetalleVentaViewModelTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(-5));

    private readonly ConsultaFalsa _consulta = new();
    private readonly VentasFalsas _ventas = new();
    private readonly CobrosFalsos _cobros = new();
    private readonly DialogosFalsos _dialogos = new();
    private readonly VentasViewModel _vm;

    public DetalleVentaViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var reloj = new RelojFijo(Ahora);
        var detalle = new DetalleVentaViewModel(
            _consulta, _ventas, _cobros, new ImagenesFalsas(), _dialogos, new RecibosFalsos().ViewModel(), reloj);
        _vm = new VentasViewModel(_consulta, detalle, new VentaPorAbrir(), new ImagenesFalsas(), reloj);
    }

    [Fact]
    public async Task ElegirVenta_CargaElDetalle()
    {
        await _vm.CargarAsync();

        _vm.VentaSeleccionada = _vm.Ventas[0];
        await Task.Yield();

        var detalle = _vm.Detalle;
        detalle.Textos!.Titulo.ShouldBe("Venta N° 2");
        detalle.Lineas.Single().RutaImagen.ShouldBe("detalle/abc.jpg");
        detalle.Textos!.Falta.ShouldBe("Falta $ 70.000");
        detalle.Textos!.Pagado.ShouldBe("Pagado $ 26.000");
        detalle.Textos!.Comprador.ShouldBe("Laura");
        detalle.Textos!.Momento.ShouldBe("Ayer, 9:00 a.\u00a0m. · Tienda física · a crédito");
        detalle.PuedeCobrar.ShouldBeTrue();
        detalle.Formularios.Correccion.AplicarComision.ShouldBeTrue();
        detalle.Formularios.Correccion.Comision.ShouldBe("10");
        detalle.Formularios.Correccion.Cliente.ShouldBe("Laura");
        detalle.Formularios.Abono.Metodo!.Nombre.ShouldBe("Efectivo");
        detalle.Formularios.Abono.Fecha.ShouldBe(new DateTime(2026, 12, 15));
    }

    [Fact]
    public async Task RegistrarAbono_EnviaLosDatosRefrescaYAvisa()
    {
        await ElegirLaPrimeraAsync();
        var detalle = _vm.Detalle;
        detalle.Formularios.Abono.Monto = "20.000";
        detalle.Formularios.Abono.Metodo = detalle.Formularios.Abono.MetodosPago[1];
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
        var pago = _vm.Detalle.Hitos[0].Pago;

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
        _vm.Detalle.Formularios.Correccion.AplicarComision = false;

        await _vm.Detalle.GuardarComisionCommand.ExecuteAsync(null);

        _ventas.ComisionCorregida.ShouldBe((VentaDos, (decimal?)null));
    }

    [Theory]
    [InlineData("7,5")]
    [InlineData("7.5")]
    public async Task CorregirComision_ConPuntoOConComa_EsElMismoDecimal(string escrita)
    {
        await ElegirLaPrimeraAsync();
        _vm.Detalle.Formularios.Correccion.Comision = escrita;

        await _vm.Detalle.GuardarComisionCommand.ExecuteAsync(null);

        _ventas.ComisionCorregida.ShouldBe((VentaDos, 7.5m));
    }

    [Fact]
    public async Task CorregirComision_MalEscrita_AvisaYNoGuarda()
    {
        await ElegirLaPrimeraAsync();
        _vm.Detalle.Formularios.Correccion.Comision = "1.000";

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
        _vm.Detalle.Formularios.MotivoAnulacion = "Devolvió el producto";

        await _vm.Detalle.AnularCommand.ExecuteAsync(null);

        _dialogos.UltimoMensaje!.ShouldContain("ya había pagado $ 26.000");
        _ventas.Anulada.ShouldBe((VentaDos, "Devolvió el producto"));
    }

    [Fact]
    public async Task ErrorDelServicio_SeMuestra()
    {
        await ElegirLaPrimeraAsync();
        _cobros.Error = "El abono no puede ser mayor que lo que se debe.";
        _vm.Detalle.Formularios.Abono.Monto = "999.000";

        await _vm.Detalle.RegistrarAbonoCommand.ExecuteAsync(null);

        _vm.Detalle.Aviso.Mensaje.ShouldBe(_cobros.Error);
    }

    [Fact]
    public async Task VentaAlContado_ConElPrimerPagoAnulado_MuestraElMetodoDelVigente()
    {
        _consulta.Pagos =
        [
            PagoVigente(PagoCinco, new DateTime(2026, 12, 14, 9, 0, 0), 96_000m, "Efectivo", Efectivo) with
            {
                Anulado = true,
                FechaAnulacion = new DateTime(2026, 12, 14, 9, 5, 0),
                MotivoAnulacion = "Se registró mal",
            },
            PagoVigente(Guid.CreateVersion7(), new DateTime(2026, 12, 14, 9, 5, 0), 96_000m, "Transferencia", Transferencia),
        ];

        await ElegirLaPrimeraAsync();

        _vm.Detalle.Formularios.Correccion.MetodoContado!.Nombre.ShouldBe("Transferencia");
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

    [Theory]
    [InlineData(1_000_000, 1, 99)]
    [InlineData(1_000_000, 999_999, 0)]
    [InlineData(112_000, 60_000, 46)]
    [InlineData(112_000, 0, 100)]
    public async Task Avance_NoLlegaACienMientrasDeba(int bruto, int saldo, int esperado)
    {
        _consulta.AlLeer = v => v with { Bruto = bruto, Saldo = saldo };

        await ElegirLaPrimeraAsync();

        _vm.Detalle.Textos!.Avance.ShouldBe(esperado);
    }

    private async Task ElegirLaPrimeraAsync()
    {
        await _vm.CargarAsync();
        _vm.VentaSeleccionada = _vm.Ventas[0];
        await Task.Yield();
    }
}
