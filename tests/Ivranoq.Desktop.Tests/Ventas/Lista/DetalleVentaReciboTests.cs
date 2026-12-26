using System.Globalization;
using Ivranoq.Application.Ventas;
using Ivranoq.Desktop.Tests.Dobles;
using Ivranoq.Desktop.Ventas;
using Ivranoq.Desktop.Ventas.Lista;
using Ivranoq.Desktop.Ventas.Recibos;
using Ivranoq.Domain.Common;
using static Ivranoq.Desktop.Tests.Ventas.Lista.DatosDeVentas;

namespace Ivranoq.Desktop.Tests.Ventas.Lista;

public sealed class DetalleVentaReciboTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(-5));
    private static readonly PagoRegistrado Abono =
        PagoVigente(Guid.CreateVersion7(), new DateTime(2026, 12, 15, 8, 0, 0), 20_000m, "Nequi", Transferencia);

    private readonly ConsultaFalsa _consulta = new();
    private readonly VentasFalsas _ventas = new();
    private readonly CobrosFalsos _cobros = new();
    private readonly DialogosFalsos _dialogos = new() { TextoEscrito = "Se registró dos veces" };
    private readonly RecibosFalsos _recibos = new();
    private readonly VentasViewModel _vm;
    private readonly DetalleVentaViewModel _detalle;

    public DetalleVentaReciboTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var reloj = new RelojFijo(Ahora);
        _detalle = new DetalleVentaViewModel(
            _consulta, _ventas, _cobros, new ImagenesFalsas(), _dialogos, _recibos.ViewModel(), reloj);
        _vm = new VentasViewModel(_consulta, _detalle, new VentaPorAbrir(), new ImagenesFalsas(), reloj);
        TablaSimulada.Conectar(_vm, nameof(_vm.Ventas), () => _vm.VentaSeleccionada = null);
    }

    private ReciboViewModel Recibo => _detalle.Formularios.Recibo;

    [Fact]
    public async Task Recibo_DeLaVentaYDeUnAbono_SePidenPorSeparado()
    {
        await ElegirConUnAbonoAsync();

        await _detalle.VerReciboCommand.ExecuteAsync(null);
        _detalle.Formularios.Abierto.ShouldBe(FormularioDeVenta.Recibo);
        Recibo.Titulo.ShouldBe("Recibo de venta N° 2");
        await Recibo.CopiarCommand.ExecuteAsync(null);

        await _detalle.VerReciboCommand.ExecuteAsync(Abono);
        _detalle.Formularios.Abierto.ShouldBe(FormularioDeVenta.Recibo);
        Recibo.Titulo.ShouldBe("Recibo de abono N° 2-1");
        await Recibo.CopiarCommand.ExecuteAsync(null);

        _recibos.Pedidos.Select(p => (p.Venta, p.Pago)).ShouldBe([(VentaDos, null), (VentaDos, Abono.Id)]);

        await _detalle.VerReciboCommand.ExecuteAsync(Abono);
        _detalle.Formularios.Abierto.ShouldBe(FormularioDeVenta.Ninguno);
    }

    [Fact]
    public async Task Recibo_DeUnaAnulada_SePuedeSacar()
    {
        _consulta.AlLeer = v => v with { Anulada = true, FechaAnulacion = Ahora.DateTime, MotivoAnulacion = "Devolvió el producto" };
        await ElegirConUnAbonoAsync();

        foreach (var pago in new[] { null, Abono })
        {
            _detalle.VerReciboCommand.CanExecute(pago).ShouldBeTrue();
            await _detalle.VerReciboCommand.ExecuteAsync(pago);
            await Recibo.CopiarCommand.ExecuteAsync(null);
        }

        _recibos.Pedidos.Select(p => p.Pago).ShouldBe([null, Abono.Id]);
        _recibos.Sistema.Copiados.Count.ShouldBe(2);
    }

    [Theory]
    [InlineData(false, "Abono registrado.")]
    [InlineData(true, "Venta saldada: ya no debe nada.")]
    public async Task RegistrarAbono_AbreSuRecibo(bool saldar, string aviso)
    {
        await ElegirAsync(VentaDos);
        var anterior = Abono with { Id = Guid.CreateVersion7(), Registrado = Abono.Registrado.AddHours(-1) };

        // La lista va por fecha, y el último anotado puede ser de un día anterior.
        await CobrarAsync(saldar, Abono with { Fecha = new DateTime(2026, 12, 14) }, anterior);

        _detalle.Formularios.Abierto.ShouldBe(FormularioDeVenta.Recibo);
        Recibo.Titulo.ShouldBe("Recibo de abono N° 2-2");
        _detalle.Aviso.Mensaje.ShouldBe(aviso);
        await Recibo.CopiarCommand.ExecuteAsync(null);
        _recibos.Pedidos.Single().Pago.ShouldBe(Abono.Id);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TrasAbonar_ConElRelojAtrasado_AbreElReciboDeEseAbono(bool saldar)
    {
        await ElegirAsync(VentaDos);
        var deAntes = Abono with { Id = Guid.CreateVersion7(), Registrado = Abono.Registrado.AddHours(1) };

        await CobrarAsync(saldar, Abono, deAntes);

        _detalle.Formularios.Abierto.ShouldBe(FormularioDeVenta.Recibo);
        await Recibo.CopiarCommand.ExecuteAsync(null);
        _recibos.Pedidos.Single().Pago.ShouldBe(Abono.Id);
    }

    [Fact]
    public async Task RegistrarAbono_SinPoderLeerAjustes_AbreSuReciboYSePuedeCopiar()
    {
        await ElegirAsync(VentaDos);
        _recibos.Configuracion.Lectura = Task.FromException(new InvalidOperationException());

        await CobrarAsync(saldar: false, Abono);

        _detalle.Aviso.Mensaje.ShouldBe("Abono registrado.");
        _detalle.Formularios.Abierto.ShouldBe(FormularioDeVenta.Recibo);
        await Recibo.CopiarCommand.ExecuteAsync(null);
        _recibos.Sistema.Copiados.Count.ShouldBe(1);
    }

    [Fact]
    public async Task ConElDeOtraVentaCreandose_SeCopiaElQueSeVe()
    {
        await ElegirConUnAbonoAsync();
        await _detalle.VerReciboCommand.ExecuteAsync(Abono);
        var demora = new TaskCompletionSource();
        _recibos.Demora = demora.Task;
        var vieja = Recibo.CopiarCommand.ExecuteAsync(null);

        Elegir(VentaUno);
        await _detalle.VerReciboCommand.ExecuteAsync(null);
        _recibos.Demora = Task.CompletedTask;
        await Recibo.CopiarCommand.ExecuteAsync(null);

        _recibos.Pedidos[^1].Venta.ShouldBe(VentaUno);
        _recibos.Sistema.Copiados.Count.ShouldBe(1);
        demora.SetResult();
        await vieja;
        _recibos.Sistema.Copiados.Count.ShouldBe(1);
        Recibo.Mensaje.ShouldBe("Copiado. Péguelo en el chat con Ctrl + V.");
    }

    [Fact]
    public async Task RegistrarAbono_SinPoderReleerLaVenta_NoAbreNingunRecibo()
    {
        await ElegirAsync(VentaDos);
        _consulta.LecturasQueFallan = 1;

        await Should.ThrowAsync<InvalidOperationException>(() => CobrarAsync(saldar: false, Abono));

        _detalle.Formularios.Abierto.ShouldBe(FormularioDeVenta.Ninguno);
        _detalle.Aviso.Mensaje.ShouldBe("Abono registrado.");
    }

    [Fact]
    public async Task RegistrarAbono_SiSeEligeOtraVentaMientrasSeGuarda_NoAbreNingunRecibo()
    {
        await ElegirAsync(VentaDos);
        _cobros.Pendiente = new TaskCompletionSource<Resultado>();
        var abono = CobrarAsync(saldar: false, Abono);

        Elegir(VentaUno);
        _cobros.Pendiente.SetResult(Resultado.Exito());
        await abono;

        _detalle.Venta!.Id.ShouldBe(VentaUno);
        SinRecibo();
    }

    // Con un abono anterior en las dos ventas: ninguno es el que se acaba de anotar.
    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public async Task RegistrarAbono_SiSeEligeOtraVentaMientrasSeRelee_NoAbreNingunRecibo(int primera, int segunda)
    {
        await ElegirConUnAbonoAsync();
        _consulta.RetenerDetalles = true;
        var abono = CobrarAsync(saldar: false, Abono with { Id = Guid.CreateVersion7(), Registrado = Ahora.DateTime });

        Elegir(VentaUno);
        foreach (int lectura in new[] { primera, segunda })
        {
            _consulta.ResponderDetalle(lectura);
            SinRecibo();
        }

        await abono;
        SinRecibo();
        _detalle.Venta!.Id.ShouldBe(VentaUno);
    }

    [Fact]
    public async Task RegistrarAbono_ConUnaCorreccionEmpezada_NoSeLaQuita()
    {
        await ElegirAsync(VentaDos);
        _cobros.Pendiente = new TaskCompletionSource<Resultado>();
        var abono = CobrarAsync(saldar: false, Abono);
        _detalle.AbrirCommand.Execute(FormularioDeVenta.Correccion);
        _detalle.Formularios.Correccion.Cliente = "Pedro";

        _cobros.Pendiente.SetResult(Resultado.Exito());
        await abono;

        _detalle.Formularios.Abierto.ShouldBe(FormularioDeVenta.Correccion);
        _detalle.Formularios.Correccion.Cliente.ShouldBe("Pedro");
    }

    [Theory]
    [InlineData("otra venta")]
    [InlineData("ninguna")]
    [InlineData("anular el abono")]
    [InlineData("otro formulario")]
    public async Task AlPasarAOtraCosa_ElReciboSeOlvidaYLaCopiaPendienteNoSale(string cual)
    {
        await ElegirConUnAbonoAsync();
        await _detalle.VerReciboCommand.ExecuteAsync(Abono);
        var demora = new TaskCompletionSource();
        _recibos.Demora = demora.Task;
        var copia = Recibo.CopiarCommand.ExecuteAsync(null);

        switch (cual)
        {
            case "otra venta":
                Elegir(VentaUno);
                break;
            case "ninguna":
                _vm.VentaSeleccionada = null;
                break;
            case "anular el abono":
                await _detalle.AnularAbonoCommand.ExecuteAsync(Abono);
                break;
            default:
                _detalle.AbrirCommand.Execute(FormularioDeVenta.Anulacion);
                break;
        }

        demora.SetResult();
        await copia;

        _detalle.Formularios.Abierto.ShouldNotBe(FormularioDeVenta.Recibo);
        Recibo.Titulo.ShouldBeEmpty();
        Recibo.Mensaje.ShouldBeEmpty();
        _recibos.Sistema.Copiados.ShouldBeEmpty();
    }

    [Fact]
    public async Task AnularLaVenta_NoDejaSuReciboALaVista()
    {
        await ElegirConUnAbonoAsync();
        _detalle.AbrirCommand.Execute(FormularioDeVenta.Anulacion);
        _detalle.Formularios.MotivoAnulacion = "Devolvió el producto";
        _ventas.Pendiente = new TaskCompletionSource<Resultado>();
        var anular = _detalle.AnularCommand.ExecuteAsync(null);
        await _detalle.VerReciboCommand.ExecuteAsync(null);

        _ventas.Pendiente.SetResult(Resultado.Exito());
        await anular;

        _detalle.Formularios.Abierto.ShouldBe(FormularioDeVenta.Ninguno);
        Recibo.Titulo.ShouldBeEmpty();
    }

    private void SinRecibo()
    {
        _detalle.Formularios.Abierto.ShouldBe(FormularioDeVenta.Ninguno);
        Recibo.Titulo.ShouldBeEmpty();
    }

    private async Task ElegirConUnAbonoAsync()
    {
        _consulta.Pagos = [.. _consulta.Pagos, Abono];
        await ElegirAsync(VentaDos);
    }

    private async Task ElegirAsync(Guid venta)
    {
        await _vm.CargarAsync();
        Elegir(venta);
    }

    private void Elegir(Guid venta) => _vm.VentaSeleccionada = _vm.Ventas.Single(f => f.Venta.Id == venta);

    private Task CobrarAsync(bool saldar, PagoRegistrado creado, params PagoRegistrado[] otros)
    {
        _cobros.PagoCreado = creado.Id;
        _detalle.AbrirCommand.Execute(FormularioDeVenta.Abono);
        _detalle.Formularios.Abono.Monto = "20.000";
        _consulta.Pagos = [.. _consulta.Pagos, creado, .. otros];
        return saldar ? _detalle.SaldarCommand.ExecuteAsync(null) : _detalle.RegistrarAbonoCommand.ExecuteAsync(null);
    }
}
