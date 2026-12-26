using System.Globalization;
using Ivranoq.Desktop.Tests.Dobles;
using Ivranoq.Desktop.Ventas;
using Ivranoq.Desktop.Ventas.Lista;
using Ivranoq.Domain.Common;
using static Ivranoq.Desktop.Tests.Ventas.Lista.DatosDeVentas;

namespace Ivranoq.Desktop.Tests.Ventas.Lista;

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

    // "Guardar abono" no pide confirmación: iría a la venta de antes y no a la marcada en la lista.
    [Fact]
    public async Task SiFallaLaLecturaDeOtraVenta_NoSigueALaVistaLaAnterior()
    {
        await _detalle.CargarAsync(VentaDos);
        _detalle.AbrirCommand.Execute(FormularioDeVenta.Abono);
        _consulta.LecturasQueFallan = 1;

        await Should.ThrowAsync<InvalidOperationException>(() => _detalle.CargarAsync(VentaUno));

        _detalle.HayVenta.ShouldBeFalse();
        await HacerAsync("abono");
        Guardados.ShouldBe(0);
    }

    [Fact]
    public async Task SiFallaLaRelecturaDeLaMisma_NoSePierdeLoQueSeCorregia()
    {
        await _detalle.CargarAsync(VentaDos);
        _detalle.AbrirCommand.Execute(FormularioDeVenta.Abono);
        _detalle.Formularios.Abono.Monto = "20.000";
        _consulta.LecturasQueFallan = 1;

        await Should.ThrowAsync<InvalidOperationException>(() => _detalle.CargarAsync(VentaDos));

        _detalle.Venta!.Id.ShouldBe(VentaDos);
        _detalle.Formularios.Abierto.ShouldBe(FormularioDeVenta.Abono);
        _detalle.Formularios.Abono.Monto.ShouldBe("20.000");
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
