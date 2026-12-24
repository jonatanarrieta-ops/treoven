using System.Globalization;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Ventas.Vender;
using Ledger.Domain.Configuracion;
using Wpf.Ui.Controls;

namespace Ledger.Desktop.Tests.Ventas.Vender;

// Lo que queda a la vista después de cobrar: la venta, cómo pagó y su recibo.
public sealed class LoCobradoTests
{
    private readonly VentasFalsas _ventas = new();
    private readonly ProductosFalsos _productos = new();
    private readonly RecibosFalsos _recibos = new();
    private readonly RegistroFalso<VenderViewModel> _registro = new();
    private readonly VenderViewModel _vm;

    public LoCobradoTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _vm = new VenderViewModel(
            _ventas, _productos, new ImagenesFalsas(), new VentanasDeCajaFalsas(), _recibos.ViewModel(), _registro);
    }

    [Fact]
    public async Task Cobrar_MuestraLoCobradoYSuRecibo()
    {
        await CobrarAsync();

        _vm.Cobrada.ShouldBe(new VentaCobrada(7, "$ 48.000", "De contado, en efectivo"));
        _vm.Cobrada!.Titulo.ShouldBe("Venta N° 7 cobrada");
        (_vm.HayCobrada, _vm.SinLineas, _vm.Aviso.EstaVisible).ShouldBe((true, true, false));
        (_vm.Recibo.Titulo, _vm.Recibo.Detalle).ShouldBe(("Recibo N° 7", "Si el cliente lo pide"));

        await _vm.Recibo.CopiarCommand.ExecuteAsync(null);
        _recibos.Pedidos.ShouldBe([(VentasFalsas.VentaSiete, null, FormatoDeRecibo.Tirilla)]);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("")]
    public Task Cobrar_CreditoSinAbono_DiceCuantoDebe(string abono) => CobraACreditoAsync(abono, "A crédito: debe $ 48.000");

    [Theory]
    [InlineData("8.000", "A crédito: abonó $ 8.000 y debe $ 40.000")]
    [InlineData("48.000", "A crédito: pagó $ 48.000")]
    public Task Cobrar_CreditoConAbono_DiceCuantoAbonoYCuantoDebe(string abono, string esperado) => CobraACreditoAsync(abono, esperado);

    // Lo de un crédito que se cambió a contado sin borrar el abono no cuenta.
    [Fact]
    public async Task Cobrar_DeContadoConOtroMetodo_LoNombra()
    {
        await ConUnaLineaAsync();
        _vm.Cobro.Abono = "5.000";
        _vm.Cobro.MetodoSeleccionado = _vm.Cobro.MetodosPago[1];

        await _vm.CobrarCommand.ExecuteAsync(null);

        _vm.Cobrada!.ComoPago.ShouldBe("De contado, con Transferencia");
    }

    // Mientras se guarda, la pantalla sigue viva: lo cobrado es lo que se mandó a guardar.
    [Fact]
    public async Task Cobrar_SiSeCambiaAlgoMientrasSeGuarda_MuestraLoGuardado()
    {
        var guardado = new TaskCompletionSource();
        _ventas.Registro = guardado.Task;
        await ConUnaLineaAsync();
        var cobro = _vm.CobrarCommand.ExecuteAsync(null);

        _vm.Carrito.Lineas[0].TextoPrecio = "1.000";
        _vm.Cobro.MetodoSeleccionado = _vm.Cobro.MetodosPago[1];
        guardado.SetResult();
        await cobro;

        _vm.Cobrada.ShouldBe(new VentaCobrada(7, "$ 48.000", "De contado, en efectivo"));
    }

    [Fact]
    public async Task Cobrar_NoCreaNingunPdf()
    {
        await CobrarAsync();

        _recibos.Pedidos.ShouldBeEmpty();
    }

    // La venta ya está guardada: un error general justo después haría creer que no se cobró.
    [Fact]
    public async Task Cobrar_SiFallaAlReleer_IgualMuestraLoCobrado()
    {
        var falla = new InvalidOperationException("base ocupada");
        await ConUnaLineaAsync();
        _ventas.Lectura = Task.FromException(falla);

        await _vm.CobrarCommand.ExecuteAsync(null);

        (_vm.HayCobrada, _vm.SinLineas, _vm.Recibo.Titulo).ShouldBe((true, true, "Recibo N° 7"));
        (_vm.Aviso.EstaVisible, _vm.Aviso.Severidad).ShouldBe((true, InfoBarSeverity.Warning));
        _vm.Aviso.Mensaje.ShouldStartWith("La venta N° 7 sí quedó guardada, pero");
        _registro.Errores.ShouldBe([falla]);

        await _vm.CobrarCommand.ExecuteAsync(null);
        _ventas.Llamadas.ShouldBe(1);
    }

    [Fact]
    public async Task Cobrar_SiAlVolverSePudoLeer_LaFallaDeAntesNoAvisa()
    {
        var lectura = new TaskCompletionSource();
        await ConUnaLineaAsync();
        _ventas.Lectura = lectura.Task;
        var cobro = _vm.CobrarCommand.ExecuteAsync(null);
        _vm.OlvidarLoCobrado();
        _ventas.Lectura = Task.CompletedTask;
        await _vm.CargarAsync();

        lectura.SetException(new InvalidOperationException());
        await cobro;

        _vm.Aviso.EstaVisible.ShouldBeFalse();
        _registro.Errores.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Cobrar_SinPoderLeerAjustes_IgualMuestraLoCobradoYSuRecibo()
    {
        _recibos.Configuracion.Lectura = Task.FromException(new InvalidOperationException());

        await CobrarAsync();

        (_vm.HayCobrada, _vm.Recibo.Titulo, _vm.Recibo.Fallo).ShouldBe((true, "Recibo N° 7", true));
        _vm.Aviso.EstaVisible.ShouldBeFalse();
    }

    [Theory]
    [InlineData("ficha")]
    [InlineData("código")]
    [InlineData("búsqueda")]
    public async Task AgregarUnProducto_QuitaLoCobrado(string como)
    {
        await CobrarAsync();
        var demora = new TaskCompletionSource();
        _recibos.Demora = demora.Task;
        var copia = _vm.Recibo.CopiarCommand.ExecuteAsync(null);

        if (como == "ficha")
        {
            _vm.AgregarCommand.Execute(_vm.Productos[0]);
        }
        else
        {
            _vm.Texto = como == "código" ? "TER-01" : "termo";
            _vm.AgregarBuscadoCommand.Execute(null);
        }

        (_vm.HayCobrada, _vm.Recibo.Titulo).ShouldBe((false, string.Empty));
        demora.SetResult();
        await copia;
        _recibos.Sistema.Copiados.ShouldBeEmpty();
    }

    [Fact]
    public async Task TocarUnProductoAgotado_LoDiceYConservaLoCobrado()
    {
        _ventas.AlRegistrar = _ => _productos.CambiarStock(ProductosFalsos.Libreta, 0);
        await CobrarAsync();

        _vm.AgregarCommand.Execute(_vm.Productos[0]);

        _vm.Aviso.Mensaje.ShouldBe("\"Libreta larga\" está agotado.");
        (_vm.HayCobrada, _vm.Recibo.Titulo).ShouldBe((true, "Recibo N° 7"));
    }

    [Fact]
    public async Task F12ConLoCobradoALaVista_NoHaceNada()
    {
        await CobrarAsync();
        var cobrada = _vm.Cobrada;

        await _vm.CobrarCommand.ExecuteAsync(null);

        _ventas.Llamadas.ShouldBe(1);
        _vm.Aviso.EstaVisible.ShouldBeFalse();
        _vm.Cobrada.ShouldBeSameAs(cobrada);
    }

    [Fact]
    public async Task OtraVenta_MuestraLaNuevaYSuRecibo()
    {
        await CobrarAsync();
        await _vm.Recibo.CopiarCommand.ExecuteAsync(null);
        _vm.AgregarCommand.Execute(_vm.Productos[1]);

        await _vm.CobrarCommand.ExecuteAsync(null);

        _ventas.Llamadas.ShouldBe(2);
        _vm.Cobrada!.Total.ShouldBe("$ 18.000");
        (_vm.Recibo.Titulo, _vm.Recibo.Mensaje).ShouldBe(("Recibo N° 7", string.Empty));
    }

    [Fact]
    public async Task VolverAVender_NoMuestraLaAnterior()
    {
        await CobrarAsync();

        _vm.OlvidarLoCobrado();
        await _vm.CargarAsync();

        (_vm.HayCobrada, _vm.Cobrada, _vm.Recibo.Titulo).ShouldBe((false, null, string.Empty));
    }

    // Si se cobró y se salió antes de que terminara de guardar, nadie ha visto todavía que quedó cobrada.
    [Fact]
    public async Task SalirMientrasSeGuarda_AlVolverDiceQueSeCobro()
    {
        var guardado = new TaskCompletionSource();
        _ventas.Registro = guardado.Task;
        await ConUnaLineaAsync();
        var cobro = _vm.CobrarCommand.ExecuteAsync(null);
        _vm.OlvidarLoCobrado();
        guardado.SetResult();
        await cobro;

        await _vm.CargarAsync();

        (_vm.HayCobrada, _vm.Recibo.Titulo).ShouldBe((true, "Recibo N° 7"));
    }

    [Fact]
    public async Task LoCobrado_AvisaALaPantallaCuandoLlegaYCuandoSeVa()
    {
        await ConUnaLineaAsync();
        var avisos = new List<bool>();
        _vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(VenderViewModel.HayCobrada))
            {
                avisos.Add(_vm.HayCobrada);
            }
        };

        await _vm.CobrarCommand.ExecuteAsync(null);
        _vm.AgregarCommand.Execute(_vm.Productos[0]);

        avisos.ShouldBe([true, false]);
    }

    // El signo no se separa de su cifra al cambiar de renglón.
    private async Task CobraACreditoAsync(string abono, string esperado)
    {
        await ConUnaLineaAsync();
        _vm.Cobro.Cliente = "Laura";
        _vm.Cobro.EsCredito = true;
        _vm.Cobro.Abono = abono;

        await _vm.CobrarCommand.ExecuteAsync(null);

        _vm.Cobrada!.ComoPago.ShouldBe(esperado.Replace("$ ", "$\u00A0", StringComparison.Ordinal));
    }

    private async Task ConUnaLineaAsync()
    {
        await _vm.CargarAsync();
        _vm.AgregarCommand.Execute(_vm.Productos[0]);
    }

    private async Task CobrarAsync()
    {
        await ConUnaLineaAsync();
        await _vm.CobrarCommand.ExecuteAsync(null);
        _vm.HayCobrada.ShouldBeTrue();
    }
}
