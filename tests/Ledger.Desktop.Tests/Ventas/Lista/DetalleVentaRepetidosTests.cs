using System.Globalization;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Ventas;
using Ledger.Desktop.Ventas.Lista;
using Ledger.Domain.Common;
using static Ledger.Desktop.Tests.Ventas.Lista.DatosDeVentas;

namespace Ledger.Desktop.Tests.Ventas.Lista;

// Lo ya guardado no se puede guardar otra vez, aunque la venta todavía no se haya vuelto a leer.
public sealed class DetalleVentaRepetidosTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(-5));

    private readonly ConsultaFalsa _consulta = new();
    private readonly VentasFalsas _ventas = new();
    private readonly CobrosFalsos _cobros = new();
    private readonly DialogosFalsos _dialogos = new() { TextoEscrito = "Se registró dos veces" };
    private readonly RelojFijo _reloj = new(Ahora);
    private readonly DetalleVentaViewModel _detalle;

    public DetalleVentaRepetidosTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _detalle = new DetalleVentaViewModel(
            _consulta, _ventas, _cobros, new ImagenesFalsas(), _dialogos, new RecibosFalsos().ViewModel(), _reloj);
    }

    public static TheoryData<string, FormularioDeVenta> Acciones => new()
    {
        { "abono", FormularioDeVenta.Abono },
        { "saldar", FormularioDeVenta.Abono },
        { "anular abono", FormularioDeVenta.Ninguno },
        { "comisión", FormularioDeVenta.Correccion },
        { "datos", FormularioDeVenta.Correccion },
        { "anular", FormularioDeVenta.Anulacion },
    };

    private int Guardados => _ventas.Llamadas + _cobros.Llamadas;

    [Theory]
    [MemberData(nameof(Acciones))]
    public async Task GuardarMientrasSeLeeOtraVenta_NoSePuedeRepetir(string cual, FormularioDeVenta formulario)
    {
        await _detalle.CargarAsync(VentaDos);
        _detalle.AbrirCommand.Execute(formulario);
        _consulta.RetenerDetalles = true;
        var otra = _detalle.CargarAsync(VentaUno);

        await HacerAsync(cual);

        QuedoCerradoYSinAcciones();
        await HacerAsync(cual);
        Guardados.ShouldBe(1);

        _consulta.ResponderDetalle(0);
        await otra;
        _detalle.Venta!.Id.ShouldBe(VentaUno);
        _detalle.AnularAbonoCommand.CanExecute(_consulta.Pagos[0]).ShouldBeTrue();
    }

    [Theory]
    [MemberData(nameof(Acciones))]
    public async Task GuardarYNoPoderLeerLaVenta_AvisaQueSeGuardoYNoSePuedeRepetir(string cual, FormularioDeVenta formulario)
    {
        int cambios = 0;
        _detalle.Cambio += (_, _) => cambios++;
        await _detalle.CargarAsync(VentaDos);
        _detalle.AbrirCommand.Execute(formulario);
        _consulta.LecturasQueFallan = 1;

        await Should.ThrowAsync<InvalidOperationException>(() => HacerAsync(cual));

        cambios.ShouldBe(1);
        _detalle.Aviso.EstaVisible.ShouldBeTrue();
        _detalle.Aviso.Severidad.ShouldBe(Wpf.Ui.Controls.InfoBarSeverity.Success);
        QuedoCerradoYSinAcciones();
        await HacerAsync(cual);
        Guardados.ShouldBe(1);
        _detalle.Aviso.EstaVisible.ShouldBeTrue();
    }

    [Fact]
    public async Task GuardarOtroAbonoYFallar_NoDejaElAvisoDelAnterior()
    {
        await _detalle.CargarAsync(VentaDos);
        _detalle.AbrirCommand.Execute(FormularioDeVenta.Abono);
        await HacerAsync("abono");
        _detalle.AbrirCommand.Execute(FormularioDeVenta.Abono);
        _detalle.Aviso.Mensaje.ShouldBe("Abono registrado.");
        _detalle.Aviso.EstaVisible.ShouldBeTrue();
        _cobros.Pendiente = new TaskCompletionSource<Resultado>();
        _cobros.Pendiente.SetException(new InvalidOperationException("No se pudo guardar."));

        await Should.ThrowAsync<InvalidOperationException>(() => HacerAsync("abono"));

        _detalle.Aviso.EstaVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task SiFallaLaLectura_AlRefrescarLaListaSeVuelveALeerYSigueElAviso()
    {
        var lista = new VentasViewModel(_consulta, _detalle, new VentaPorAbrir(), new ImagenesFalsas(), _reloj);
        await lista.CargarAsync();
        lista.VentaSeleccionada = lista.Ventas[0];
        _consulta.LecturasQueFallan = 1;
        _consulta.AlLeer = v => v with { Saldo = 50_000m };

        await Should.ThrowAsync<InvalidOperationException>(() => HacerAsync("abono"));

        _detalle.Venta!.Saldo.ShouldBe(50_000m);
        _detalle.AnularAbonoCommand.CanExecute(_consulta.Pagos[0]).ShouldBeTrue();
        _detalle.Aviso.EstaVisible.ShouldBeTrue();
        _detalle.Aviso.Mensaje.ShouldBe("Abono registrado.");
    }

    private void QuedoCerradoYSinAcciones()
    {
        _detalle.Formularios.Abierto.ShouldBe(FormularioDeVenta.Ninguno);
        _detalle.Formularios.Abono.Monto.ShouldBeEmpty();
        _detalle.Formularios.MotivoAnulacion.ShouldBeEmpty();
        new[]
        {
            _detalle.AbrirCommand.CanExecute(FormularioDeVenta.Abono),
            _detalle.RegistrarAbonoCommand.CanExecute(null),
            _detalle.SaldarCommand.CanExecute(null),
            _detalle.AnularAbonoCommand.CanExecute(_consulta.Pagos[0]),
            _detalle.GuardarComisionCommand.CanExecute(null),
            _detalle.GuardarDatosCommand.CanExecute(null),
            _detalle.AnularCommand.CanExecute(null),
        }.ShouldAllBe(puede => !puede);
    }

    // Como si el segundo clic se adelantara a que el botón se apague: la orden no mira CanExecute.
    private Task HacerAsync(string accion)
    {
        _detalle.Formularios.Abono.Monto = "20.000";
        _detalle.Formularios.MotivoAnulacion = "Se registró dos veces";
        return accion switch
        {
            "abono" => _detalle.RegistrarAbonoCommand.ExecuteAsync(null),
            "saldar" => _detalle.SaldarCommand.ExecuteAsync(null),
            "anular abono" => _detalle.AnularAbonoCommand.ExecuteAsync(_consulta.Pagos[0]),
            "comisión" => _detalle.GuardarComisionCommand.ExecuteAsync(null),
            "datos" => _detalle.GuardarDatosCommand.ExecuteAsync(null),
            _ => _detalle.AnularCommand.ExecuteAsync(null),
        };
    }
}
