using System.Globalization;
using Ledger.Desktop.Caja;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Domain.Caja;
using Ledger.Domain.Common;
using static Ledger.Desktop.Tests.Caja.CajaDePrueba;

namespace Ledger.Desktop.Tests.Caja;

public sealed class AbrirAntesDeCobrarTests
{
    private readonly CajaFalsa _servicio = new() { Estado = SinAbrir() };
    private readonly RegistroFalso<AbrirAntesDeCobrarViewModel> _registro = new();
    private readonly AbrirAntesDeCobrarViewModel _pregunta;
    private int _mostradas;

    public AbrirAntesDeCobrarTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _pregunta = new AbrirAntesDeCobrarViewModel(_servicio, _registro);
    }

    [Fact]
    public async Task ProponeLaBaseAnterior()
    {
        await PreguntarAsync();

        (_pregunta.Base, _pregunta.EfectivoPrevio, _mostradas).ShouldBe(("100.000", string.Empty, 1));
    }

    [Fact]
    public async Task SinNingunaCajaAntes_ElCampoVaVacio()
    {
        _servicio.Estado = SinAbrir() with { BaseSugerida = null };

        await PreguntarAsync();

        (_pregunta.Base, _mostradas).ShouldBe((string.Empty, 1));
    }

    // Un abono de la mañana ya está en el cajón: contarlo otra vez como plata para empezar descuadraría el día.
    [Fact]
    public async Task ConUnAbonoAntesDeLaPrimeraVenta_AvisaLoMismoQueLaPantallaDeCaja()
    {
        var estado = SinAbrir() with { Hechos = [new HechoDeCaja(A(9, 5), RubroDeCaja.Abonos, Money.De(50_000m), NumeroDeVenta: 203)] };
        _servicio.Estado = estado;
        var pantalla = new CajaDePrueba(estado).ViewModel;
        await pantalla.CargarAsync();

        await PreguntarAsync();

        _pregunta.EfectivoPrevio.ShouldBe(
            "Hoy ya entraron $\u00a050.000 en efectivo. Al abrir la caja quedan incluidos: no los cuente aquí.");
        _pregunta.EfectivoPrevio.ShouldBe(pantalla.EfectivoPrevio);
    }

    [Fact]
    public async Task ConLaCajaAbiertaOCerrada_NoPregunta()
    {
        _servicio.Estado = Abierta();
        (await PreguntarAsync()).ShouldBe(AntesDeCobrar.Cobrar);

        _servicio.Estado = CerradaHoy();
        (await PreguntarAsync()).ShouldBe(AntesDeCobrar.Cobrar);

        _mostradas.ShouldBe(0);
    }

    [Fact]
    public async Task SiLaCajaNoSePuedeLeer_SeCobraSinPreguntarYQuedaEnElRegistro()
    {
        _servicio.ErrorAlLeer = new InvalidOperationException("base dañada");

        (await PreguntarAsync()).ShouldBe(AntesDeCobrar.Cobrar);

        _mostradas.ShouldBe(0);
        _registro.Errores.ShouldBe([_servicio.ErrorAlLeer]);
    }

    [Fact]
    public async Task SinResponder_CancelaElCobro() => (await PreguntarAsync()).ShouldBe(AntesDeCobrar.Cancelar);

    [Fact]
    public async Task CobrarSinAbrir_NoAbreNada()
    {
        (await PreguntarAsync(() => _pregunta.CobrarSinAbrirCommand.Execute(null))).ShouldBe(AntesDeCobrar.Cobrar);

        _servicio.Abiertas.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("cien mil")]
    [InlineData("45.50")]
    public async Task Abrir_ConTextoNoEntendido_DiceLoMismoQueLaPantallaDeCajaYNoCobra(string texto)
    {
        int porCorregir = 0;
        _pregunta.BasePorCorregir += (_, _) => porCorregir++;
        var decision = await PreguntarAsync(() =>
        {
            _pregunta.Base = texto;
            _pregunta.AbrirYCobrarCommand.Execute(null);
        });

        (decision, porCorregir).ShouldBe((AntesDeCobrar.Cancelar, 1));
        _servicio.Abiertas.ShouldBeEmpty();
        _pregunta.Aviso.Mensaje.ShouldBe("Escriba con cuánta plata empieza, por ejemplo 100.000. Si el cajón está vacío, escriba 0.");

        _pregunta.Base = "0";
        _pregunta.Aviso.EstaVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task DobleClicEnAbrir_AbreUnaSolaCajaYDecideUnaSolaVez()
    {
        var espera = new TaskCompletionSource();
        _servicio.Espera = espera.Task;
        int decididas = 0;
        _pregunta.Decidida += (_, _) => decididas++;
        await PreguntarAsync();

        var primera = _pregunta.AbrirYCobrarCommand.ExecuteAsync(null);
        await _pregunta.AbrirYCobrarCommand.ExecuteAsync(null);
        _pregunta.CobrarSinAbrirCommand.Execute(null);
        (_pregunta.Abriendo, decididas).ShouldBe((true, 0));
        espera.SetResult();
        await primera;
        await _pregunta.AbrirYCobrarCommand.ExecuteAsync(null);
        _pregunta.CobrarSinAbrirCommand.Execute(null);

        _servicio.Abiertas.ShouldBe([100_000m]);
        (_pregunta.Decision, decididas).ShouldBe((AntesDeCobrar.Cobrar, 1));
    }

    // El error inesperado lo dice el programa. La ventana sigue ahí y se puede volver a intentar.
    [Fact]
    public async Task ConUnaFallaInesperadaAlAbrir_NoCobraYSePuedeSeguir()
    {
        await PreguntarAsync();
        _servicio.Excepcion = new InvalidOperationException("disco lleno");

        await Should.ThrowAsync<InvalidOperationException>(() => _pregunta.AbrirYCobrarCommand.ExecuteAsync(null));
        (_pregunta.Decision, _pregunta.Abriendo).ShouldBe((AntesDeCobrar.Cancelar, false));

        _servicio.Excepcion = null;
        await _pregunta.AbrirYCobrarCommand.ExecuteAsync(null);
        _pregunta.Decision.ShouldBe(AntesDeCobrar.Cobrar);
    }

    // Cada venta pasa por aquí: lo que tarda se deja para cuando sí se va a preguntar.
    [Fact]
    public async Task SiNoHayQuePreguntar_NoRevisaNiLeeLaCajaCompleta()
    {
        _servicio.Estado = Abierta();
        int revisadas = 0;

        await PreguntarAsync(revisar: () =>
        {
            revisadas++;
            return true;
        });

        (revisadas, _servicio.Lecturas).ShouldBe((0, 0));
    }

    [Fact]
    public async Task SiLaVentaNoPasaLaRevision_NoPreguntaNiCobra()
    {
        (await PreguntarAsync(revisar: () => false)).ShouldBe(AntesDeCobrar.Cancelar);

        (_mostradas, _servicio.Lecturas).ShouldBe((0, 0));
    }

    [Fact]
    public async Task SiFallaSoloLaLecturaCompleta_SeCobraSinPreguntarYQuedaEnElRegistro()
    {
        var falla = new InvalidOperationException("base dañada");

        var decision = await PreguntarAsync(revisar: () =>
        {
            _servicio.ErrorAlLeer = falla;
            return true;
        });

        (decision, _mostradas).ShouldBe((AntesDeCobrar.Cobrar, 0));
        _registro.Errores.ShouldBe([falla]);
    }

    [Fact]
    public async Task SiLaVentanaNoSePuedeMostrar_SeCobraYQuedaEnElRegistro()
    {
        var falla = new InvalidOperationException("la ventana no se pudo crear");

        (await PreguntarAsync(() => throw falla)).ShouldBe(AntesDeCobrar.Cobrar);

        _registro.Errores.ShouldBe([falla]);
        _servicio.Abiertas.ShouldBeEmpty();
    }

    // Lo que falla al revisar es de la venta, no de la caja: no se cobra.
    [Fact]
    public async Task SiRevisarFalla_NoSeCobraNiSeTomaComoFallaDeLaCaja()
    {
        var falla = new InvalidOperationException("base dañada");

        (await Should.ThrowAsync<InvalidOperationException>(() => PreguntarAsync(revisar: () => throw falla))).ShouldBe(falla);

        _registro.Errores.ShouldBeEmpty();
    }

    private Task<AntesDeCobrar> PreguntarAsync(Action? responder = null, Func<bool>? revisar = null) => _pregunta.PreguntarAsync(
        () => Task.FromResult(revisar?.Invoke() ?? true),
        () =>
        {
            _mostradas++;
            responder?.Invoke();
        });
}
