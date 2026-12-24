using System.Globalization;
using Ledger.Desktop.Caja;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Ventas.Vender;
using Microsoft.Extensions.Logging.Abstractions;
using static Ledger.Desktop.Tests.Caja.CajaDePrueba;

namespace Ledger.Desktop.Tests.Ventas.Vender;

// La pregunta de la primera venta del día, con su ViewModel de verdad y la ventana respondida por la prueba.
public sealed class VenderConLaCajaTests
{
    private readonly VentasFalsas _ventas = new();
    private readonly CajaFalsa _caja = new() { Estado = SinAbrir() };
    private readonly VentanasDeCajaFalsas _ventanas = new();
    private readonly VenderViewModel _vm;
    private Action<AbrirAntesDeCobrarViewModel> _responder = _ => { };
    private AbrirAntesDeCobrarViewModel? _mostrada;

    public VenderConLaCajaTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _vm = new VenderViewModel(
            _ventas, new ProductosFalsos(), new ImagenesFalsas(), _ventanas,
            new RecibosFalsos().ViewModel(), new RegistroFalso<VenderViewModel>());
        _ventanas.AlPreguntar = revisar =>
        {
            var pregunta = new AbrirAntesDeCobrarViewModel(_caja, NullLogger<AbrirAntesDeCobrarViewModel>.Instance);
            return pregunta.PreguntarAsync(revisar, () =>
            {
                _mostrada = pregunta;
                _ventas.Llamadas.ShouldBe(0, "La venta se registró antes de preguntar.");
                _responder(pregunta);
            });
        };
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PrimeraVentaDelDia_PreguntaPorLaCaja(bool credito)
    {
        await ConUnaLineaAsync();
        _vm.Cobro.Cliente = "Laura";
        _vm.Cobro.EsCredito = credito;
        _vm.Cobro.MetodoSeleccionado = _vm.Cobro.MetodosPago[1];

        await _vm.CobrarCommand.ExecuteAsync(null);

        _mostrada.ShouldNotBeNull();
    }

    [Fact]
    public async Task CobrarSinAbrir_RegistraLaVenta()
    {
        await ConUnaLineaAsync();
        _responder = p => p.CobrarSinAbrirCommand.Execute(null);

        await _vm.CobrarCommand.ExecuteAsync(null);

        (_ventas.Llamadas, _mostrada is not null).ShouldBe((1, true));
        _caja.Abiertas.ShouldBeEmpty();
        _vm.Cobrada!.Titulo.ShouldBe("Venta N° 7 cobrada");
    }

    [Fact]
    public async Task AbrirYCobrar_AbreYRegistra()
    {
        await ConUnaLineaAsync();
        _responder = p =>
        {
            p.Base = "80.000";
            p.AbrirYCobrarCommand.Execute(null);
        };

        await _vm.CobrarCommand.ExecuteAsync(null);

        _caja.Abiertas.ShouldBe([80_000m]);
        _ventas.Llamadas.ShouldBe(1);
        _vm.SinLineas.ShouldBeTrue();
    }

    // Tampoco queda a la vista un error anterior que ya se corrigió: parecería la razón de no haber cobrado.
    [Fact]
    public async Task Cancelar_NoCobraYConservaElCarrito()
    {
        await ConUnaLineaAsync();
        var linea = _vm.Carrito.Lineas.Single();
        linea.TextoPrecio = "45.000";
        _vm.Cobro.Cliente = "Laura";
        _vm.Cobro.EsCredito = true;
        _vm.Cobro.Abono = "cinco mil";
        await _vm.CobrarCommand.ExecuteAsync(null);
        _vm.Aviso.EstaVisible.ShouldBeTrue();
        _vm.Cobro.Abono = "5.000";
        _vm.Texto = "libreta";

        await _vm.CobrarCommand.ExecuteAsync(null);

        _mostrada.ShouldNotBeNull();
        _ventas.Llamadas.ShouldBe(0);
        _caja.Abiertas.ShouldBeEmpty();
        _vm.Carrito.Lineas.Single().ShouldBeSameAs(linea);
        linea.TextoPrecio.ShouldBe("45.000");
        (_vm.Cobro.Cliente, _vm.Cobro.EsCredito, _vm.Cobro.Abono, _vm.Texto).ShouldBe(("Laura", true, "5.000", "libreta"));
        _vm.Aviso.EstaVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task ConVentasHoy_NoPregunta()
    {
        _caja.HayVentasHoy = true;

        await CobraSinPreguntarAsync();
    }

    [Fact]
    public async Task ConUnaCajaSinCerrar_NoPregunta()
    {
        _caja.Estado = SinCerrar();

        await CobraSinPreguntarAsync();
    }

    [Fact]
    public async Task SiLaCajaNoSePuedeLeer_CobraSinPreguntar()
    {
        _caja.ErrorAlLeer = new InvalidOperationException("base dañada");

        await CobraSinPreguntarAsync();
    }

    [Fact]
    public async Task VentaConDatosIncompletos_NoPregunta()
    {
        await _vm.CobrarCommand.ExecuteAsync(null);
        await ConUnaLineaAsync();
        _vm.Cobro.EsCredito = true;
        _vm.Cobro.Abono = "abc";
        await _vm.CobrarCommand.ExecuteAsync(null);

        (_ventanas.Preguntas, _ventas.Llamadas).ShouldBe((0, 0));
        _vm.Aviso.EstaVisible.ShouldBeTrue();
    }

    // Un crédito sin cliente o sin existencias: si se preguntara antes, la caja quedaría abierta sin haber vendido.
    [Fact]
    public async Task VentaQueElServicioRechaza_LoDiceSinPreguntar()
    {
        await ConUnaLineaAsync();
        _ventas.ErrorAlRevisar = "Una venta a crédito necesita el cliente: escriba su nombre.";

        await _vm.CobrarCommand.ExecuteAsync(null);

        (_mostrada, _ventas.Llamadas, _vm.SinLineas).ShouldBe((null, 0, false));
        (_vm.Aviso.EstaVisible, _vm.Aviso.Mensaje).ShouldBe((true, _ventas.ErrorAlRevisar));
    }

    [Fact]
    public async Task SiNoHayQuePreguntar_NiSeRevisaAparteNiSeLeeLaCajaCompleta()
    {
        _caja.Estado = Abierta();

        await CobraSinPreguntarAsync();

        (_ventas.Revisadas, _caja.Lecturas).ShouldBe((0, 0));
    }

    [Fact]
    public async Task SiAbrirFalla_MuestraElErrorYNoCobra()
    {
        await ConUnaLineaAsync();
        _caja.Error = "La plata para empezar no puede ser negativa.";
        _responder = p => p.AbrirYCobrarCommand.Execute(null);

        await _vm.CobrarCommand.ExecuteAsync(null);

        (_mostrada!.Aviso.EstaVisible, _mostrada.Aviso.Mensaje).ShouldBe((true, _caja.Error));
        _ventas.Llamadas.ShouldBe(0);
        _vm.SinLineas.ShouldBeFalse();
    }

    [Fact]
    public async Task CobrarDosVecesConLaPreguntaAbierta_PreguntaYCobraUnaSola()
    {
        await ConUnaLineaAsync();
        var respuesta = new TaskCompletionSource<AntesDeCobrar>();
        _ventanas.AlPreguntar = _ => respuesta.Task;

        var primera = _vm.CobrarCommand.ExecuteAsync(null);
        await _vm.CobrarCommand.ExecuteAsync(null);
        respuesta.SetResult(AntesDeCobrar.Cobrar);
        await primera;

        (_ventanas.Preguntas, _ventas.Llamadas).ShouldBe((1, 1));
    }

    [Fact]
    public async Task DespuesDeCancelar_SePuedeCobrar()
    {
        await ConUnaLineaAsync();
        await _vm.CobrarCommand.ExecuteAsync(null);
        _responder = p => p.CobrarSinAbrirCommand.Execute(null);

        await _vm.CobrarCommand.ExecuteAsync(null);

        (_ventanas.Preguntas, _ventas.Llamadas).ShouldBe((2, 1));
    }

    private async Task CobraSinPreguntarAsync()
    {
        await ConUnaLineaAsync();

        await _vm.CobrarCommand.ExecuteAsync(null);

        (_ventanas.Preguntas, _mostrada, _ventas.Llamadas).ShouldBe((1, null, 1));
    }

    private async Task ConUnaLineaAsync()
    {
        await _vm.CargarAsync();
        _vm.AgregarCommand.Execute(_vm.Productos[0]);
    }
}
