using System.Globalization;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Ventas;
using Ledger.Desktop.Ventas.Lista;
using Ledger.Domain.Common;
using static Ledger.Desktop.Tests.Ventas.Lista.DatosDeVentas;

namespace Ledger.Desktop.Tests.Ventas.Lista;

// Abrir, cerrar y guardar los formularios del detalle.
public sealed class DetalleVentaFormulariosTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(-5));

    private readonly ConsultaFalsa _consulta = new();
    private readonly VentasFalsas _ventas = new();
    private readonly CobrosFalsos _cobros = new();
    private readonly DialogosFalsos _dialogos = new();
    private readonly VentasViewModel _vm;

    public DetalleVentaFormulariosTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var reloj = new RelojFijo(Ahora);
        var detalle = new DetalleVentaViewModel(
            _consulta, _ventas, _cobros, new ImagenesFalsas(), _dialogos, new RecibosFalsos().ViewModel(), reloj);
        _vm = new VentasViewModel(_consulta, detalle, new VentaPorAbrir(), new ImagenesFalsas(), reloj);
    }

    [Fact]
    public async Task Abrir_ElQueYaEstabaAbierto_LoCierraYOlvidaLoEscrito()
    {
        await ElegirLaPrimeraAsync();
        var detalle = _vm.Detalle;

        detalle.AbrirCommand.Execute(FormularioDeVenta.Abono);
        detalle.Formularios.Abierto.ShouldBe(FormularioDeVenta.Abono);
        detalle.Formularios.Abono.Monto = "20.000";

        detalle.AbrirCommand.Execute(FormularioDeVenta.Abono);
        detalle.Formularios.Abierto.ShouldBe(FormularioDeVenta.Ninguno);
        detalle.Formularios.Abono.Monto.ShouldBeEmpty();

        detalle.AbrirCommand.Execute(FormularioDeVenta.Correccion);
        detalle.AbrirCommand.Execute(FormularioDeVenta.Anulacion);
        detalle.Formularios.Abierto.ShouldBe(FormularioDeVenta.Anulacion);
    }

    [Fact]
    public async Task ElegirOtraVenta_CierraElFormulario()
    {
        await ElegirLaPrimeraAsync();
        _vm.Detalle.AbrirCommand.Execute(FormularioDeVenta.Abono);
        _vm.Detalle.Formularios.Abono.Monto = "20.000";

        _vm.VentaSeleccionada = _vm.Ventas[1];

        _vm.Detalle.Formularios.Abierto.ShouldBe(FormularioDeVenta.Ninguno);
        _vm.Detalle.Formularios.Abono.Monto.ShouldBeEmpty();
    }

    // Lo que cambió en los datos no se guarda con la otra venta, aunque estuviera a medias.
    [Fact]
    public async Task ElegirOtraVenta_ConUnaCorreccionAMedias_NoSeLaLleva()
    {
        await ElegirLaPrimeraAsync();
        _vm.Detalle.AbrirCommand.Execute(FormularioDeVenta.Correccion);
        _vm.Detalle.Formularios.Correccion.Cliente = "Pedro";

        _vm.VentaSeleccionada = _vm.Ventas[1];

        _vm.Detalle.Formularios.Abierto.ShouldBe(FormularioDeVenta.Ninguno);
        _vm.Detalle.Formularios.Correccion.Cliente.ShouldBe("Laura");
    }

    [Fact]
    public async Task AbonoConExito_CierraElFormularioYAvisa()
    {
        await ElegirLaPrimeraAsync();
        _vm.Detalle.AbrirCommand.Execute(FormularioDeVenta.Abono);
        _vm.Detalle.Formularios.Abono.Monto = "20.000";

        await _vm.Detalle.RegistrarAbonoCommand.ExecuteAsync(null);

        _vm.Detalle.Formularios.Abierto.ShouldBe(FormularioDeVenta.Ninguno);
        _vm.Detalle.Aviso.EstaVisible.ShouldBeTrue();
        _vm.Detalle.Aviso.Mensaje.ShouldBe("Abono registrado.");
    }

    [Fact]
    public async Task AbonoConError_DejaElFormularioConLoEscrito()
    {
        await ElegirLaPrimeraAsync();
        _cobros.Error = "El abono no puede ser mayor que lo que se debe.";
        _vm.Detalle.AbrirCommand.Execute(FormularioDeVenta.Abono);
        _vm.Detalle.Formularios.Abono.Monto = "999.000";
        _vm.Detalle.Formularios.Abono.Metodo = _vm.Detalle.Formularios.Abono.MetodosPago[1];

        await _vm.Detalle.RegistrarAbonoCommand.ExecuteAsync(null);

        _vm.Detalle.Formularios.Abierto.ShouldBe(FormularioDeVenta.Abono);
        _vm.Detalle.Formularios.Abono.Monto.ShouldBe("999.000");
        _vm.Detalle.Formularios.Abono.Metodo!.Nombre.ShouldBe("Transferencia");
    }

    // El campo vuelve solo a la fecha anterior cuando no entiende la escrita.
    [Fact]
    public async Task Abono_ConUnaFechaQueNoSeEntendio_AvisaUnaVezYNoCobra()
    {
        await ElegirLaPrimeraAsync();
        _vm.Detalle.Formularios.Abono.AvisarFechaNoEntendida();

        await _vm.Detalle.SaldarCommand.ExecuteAsync(null);

        _vm.Detalle.Aviso.Mensaje.ShouldBe(AbonoViewModel.FechaNoEntendida);
        _cobros.Saldada.ShouldBeNull();

        await _vm.Detalle.SaldarCommand.ExecuteAsync(null);
        _cobros.Saldada.ShouldBe(VentaDos);
    }

    [Fact]
    public async Task MientrasSeGuardaUnAbono_NoSePuedeSaldar()
    {
        await ElegirLaPrimeraAsync();
        _cobros.Pendiente = new TaskCompletionSource<Resultado>();
        _vm.Detalle.AbrirCommand.Execute(FormularioDeVenta.Abono);
        _vm.Detalle.Formularios.Abono.Monto = "20.000";

        var abono = _vm.Detalle.RegistrarAbonoCommand.ExecuteAsync(null);

        _vm.Detalle.SaldarCommand.CanExecute(null).ShouldBeFalse();
        _cobros.Pendiente.SetResult(Resultado.Exito());
        await abono;
        _vm.Detalle.AbrirCommand.Execute(FormularioDeVenta.Abono);
        _vm.Detalle.SaldarCommand.CanExecute(null).ShouldBeTrue();
    }

    [Fact]
    public async Task Saldar_ConElFiltroDeLasQueDeben_CierraLaVentaYDejaElAviso()
    {
        await ElegirLaPrimeraAsync();
        _consulta.SinResultados = true;

        await _vm.Detalle.SaldarCommand.ExecuteAsync(null);

        _vm.Detalle.HayVenta.ShouldBeFalse();
        _vm.Detalle.Aviso.EstaVisible.ShouldBeTrue();
        _vm.Detalle.Aviso.Mensaje.ShouldBe("Venta saldada: ya no debe nada.");

        _vm.EstadoSeleccionado = _vm.Estados[3];
        _vm.Detalle.Aviso.EstaVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task Corregir_LaFechaAcordada_LaEnvia()
    {
        await ElegirLaPrimeraAsync();
        _vm.Detalle.Formularios.Correccion.FechaAcordada.ShouldBe(new DateTime(2026, 12, 24));
        _vm.Detalle.Formularios.Correccion.FechaAcordada = new DateTime(2027, 1, 15);

        await _vm.Detalle.GuardarDatosCommand.ExecuteAsync(null);

        _ventas.Editada!.FechaAcordada.ShouldBe(new DateOnly(2027, 1, 15));
    }

    [Fact]
    public async Task GuardarLaComision_ConOtroCambioAMedias_LoConservaYLoDice()
    {
        await ElegirLaPrimeraAsync();
        var correccion = _vm.Detalle.Formularios.Correccion;
        TablaSimulada.Conectar(correccion.Clientes, () => correccion.Cliente = string.Empty);
        TablaSimulada.Conectar(correccion.Canales, () => correccion.Canal = null);
        _vm.Detalle.AbrirCommand.Execute(FormularioDeVenta.Correccion);
        correccion.Cliente = "Pedro";
        correccion.Contacto = "3110000000";
        correccion.Comision = "5";

        await _vm.Detalle.GuardarComisionCommand.ExecuteAsync(null);

        _vm.Detalle.Formularios.Abierto.ShouldBe(FormularioDeVenta.Correccion);
        _vm.Detalle.Aviso.Mensaje.ShouldBe("Comisión corregida. Lo demás que cambió sigue sin guardar.");
        (correccion.Cliente, correccion.Contacto, correccion.Canal!.Id).ShouldBe(("Pedro", "3110000000", Tienda));

        await _vm.Detalle.GuardarDatosCommand.ExecuteAsync(null);

        _vm.Detalle.Formularios.Abierto.ShouldBe(FormularioDeVenta.Ninguno);
        _vm.Detalle.Aviso.Mensaje.ShouldBe("Datos de la venta guardados.");
        _ventas.Editada!.Cliente.ShouldBe("Pedro");
    }

    [Fact]
    public async Task BorrarElContactoDeUnClienteGuardado_CierraElFormularioYNoDiceQueFalteAlgo()
    {
        string? contacto = "3001234567";
        _consulta.AlLeer = v => v with { Contacto = contacto };
        _ventas.Clientes = [_ventas.Clientes[0] with { Contacto = contacto }];
        await ElegirLaPrimeraAsync();
        _vm.Detalle.AbrirCommand.Execute(FormularioDeVenta.Correccion);
        _vm.Detalle.Formularios.Correccion.Contacto = string.Empty;
        _ventas.Pendiente = new TaskCompletionSource<Resultado>();

        var guardar = _vm.Detalle.GuardarDatosCommand.ExecuteAsync(null);
        contacto = null;
        _ventas.Clientes = [_ventas.Clientes[0] with { Contacto = null }];
        _ventas.Pendiente.SetResult(Resultado.Exito());
        await guardar;

        _ventas.Editada!.BorrarContacto.ShouldBeTrue();
        _vm.Detalle.Formularios.Abierto.ShouldBe(FormularioDeVenta.Ninguno);
        _vm.Detalle.Formularios.Correccion.Contacto.ShouldBeEmpty();
        _vm.Detalle.Aviso.Mensaje.ShouldBe("Datos de la venta guardados.");
    }

    [Theory]
    [InlineData(false, "Datos de la venta guardados. Lo demás que cambió sigue sin guardar.")]
    [InlineData(true, "Comisión corregida. Lo demás que cambió sigue sin guardar.")]
    public async Task LoQueSeCambiaMientrasSeGuardaLaCorreccion_SigueSinGuardar(bool comision, string aviso)
    {
        await ElegirLaPrimeraAsync();
        var correccion = _vm.Detalle.Formularios.Correccion;
        _vm.Detalle.AbrirCommand.Execute(FormularioDeVenta.Correccion);
        (correccion.Cliente, correccion.Comision) = comision ? ("Laura", "5") : ("Pedro", "10");
        _ventas.Pendiente = new TaskCompletionSource<Resultado>();

        var guardar = (comision ? _vm.Detalle.GuardarComisionCommand : _vm.Detalle.GuardarDatosCommand).ExecuteAsync(null);
        (correccion.Cliente, correccion.Comision) = comision ? ("Laura", "7") : ("Pedro Pérez", "10");
        _ventas.Pendiente.SetResult(Resultado.Exito());
        await guardar;

        _vm.Detalle.Formularios.Abierto.ShouldBe(FormularioDeVenta.Correccion);
        (correccion.Cliente, correccion.Comision).ShouldBe(comision ? ("Laura", "7") : ("Pedro Pérez", "10"));
        _vm.Detalle.Aviso.Mensaje.ShouldBe(aviso);
    }

    private async Task ElegirLaPrimeraAsync()
    {
        await _vm.CargarAsync();
        _vm.VentaSeleccionada = _vm.Ventas[0];
        await Task.Yield();
    }
}
