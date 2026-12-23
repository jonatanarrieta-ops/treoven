using System.Globalization;
using Ledger.Desktop.Caja;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Domain.Caja;

namespace Ledger.Desktop.Tests.Caja;

public sealed class MoverPlataViewModelTests
{
    private readonly CajaFalsa _servicio;
    private readonly MoverPlataViewModel _mover;
    private readonly List<CampoDeMover> _porCorregir = [];
    private int _registradas;

    public MoverPlataViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _servicio = new CajaFalsa { Estado = CajaDePrueba.Abierta() };
        _mover = new MoverPlataViewModel(_servicio);
        _mover.Registrada += (_, _) => _registradas++;
        _mover.CampoPorEnfocar += (_, campo) => _porCorregir.Add(campo);
        _mover.CargarAsync(430_000m).IsCompletedSuccessfully.ShouldBeTrue();
    }

    [Fact]
    public void MoverPlata_DiceCuantoQuedaria()
    {
        _mover.EsEntrada.ShouldBeFalse();
        (_mover.Queda, _mover.TextoDeRegistrar).ShouldBe(("En el cajón debe haber $\u00a0430.000.", "Sacar"));

        _mover.Valor = "150.000";
        (_mover.Queda, _mover.TextoDeRegistrar).ShouldBe(("En el cajón quedarían $\u00a0280.000.", "Sacar $ 150.000"));

        _mover.EsEntrada = true;
        (_mover.Queda, _mover.TextoDeRegistrar).ShouldBe(("En el cajón quedarían $\u00a0580.000.", "Meter $ 150.000"));

        _mover.Valor = "ciento";
        (_mover.Queda, _mover.TextoDeRegistrar).ShouldBe(("En el cajón debe haber $\u00a0430.000.", "Meter"));
    }

    [Fact]
    public void Motivos_SugiereLosDeCadaCasoYLosDeHoy()
    {
        _mover.Motivos.ShouldBe(["Consignación en el banco", "Pago a un proveedor", "Pago del aseo"]);

        _mover.EsEntrada = true;

        // El que ya se sugiere no se repite.
        _mover.Motivos.ShouldBe(["Sencillo para dar vueltas"]);
    }

    [Theory]
    [InlineData("Pago del aseo", "")]
    [InlineData("Regalo de Navidad", "Regalo de Navidad")]
    public void CambiarDeCaso_SoloQuitaElMotivoSugeridoDelOtro(string motivo, string queda)
    {
        _mover.Motivo = motivo;

        _mover.EsEntrada = true;

        _mover.Motivo.ShouldBe(queda);
    }

    [Theory]
    [InlineData(true, TipoDeMovimientoDeCaja.Entrada)]
    [InlineData(false, TipoDeMovimientoDeCaja.Retiro)]
    public async Task Registrar_EnviaElCasoElegido(bool entra, TipoDeMovimientoDeCaja tipo)
    {
        await RegistrarAsync("$ 50.000", "Otra cosa", entra);

        _servicio.Movimientos.ShouldBe([(tipo, 50_000m, "Otra cosa")]);
        (_mover.SeRegistro, _registradas).ShouldBe((true, 1));
    }

    [Fact]
    public async Task MoverPlata_ConDobleClic_RegistraUno()
    {
        var espera = new TaskCompletionSource();
        _servicio.Espera = espera.Task;

        var primera = RegistrarAsync("50.000", "Otra cosa");
        // Con límite: sin la guarda, esperaría para siempre a la primera.
        await _mover.RegistrarCommand.ExecuteAsync(null)
            .WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        _mover.Registrando.ShouldBeTrue();
        espera.SetResult();
        await primera;
        await _mover.RegistrarCommand.ExecuteAsync(null);

        _servicio.Movimientos.ShouldHaveSingleItem();
        (_mover.Registrando, _registradas).ShouldBe((false, 1));
    }

    [Theory]
    [InlineData("", "Otra cosa", "Escriba el valor, por ejemplo 50.000.", CampoDeMover.Valor)]
    [InlineData("45.50", "Otra cosa", "Escriba el valor, por ejemplo 50.000.", CampoDeMover.Valor)]
    [InlineData("50.000", " ", "Escriba el motivo.", CampoDeMover.Motivo)]
    public async Task Registrar_SinUnDato_LoDiceYLlevaElCursor(string valor, string motivo, string error, CampoDeMover campo)
    {
        await RegistrarAsync(valor, motivo);

        _servicio.Movimientos.ShouldBeEmpty();
        (_mover.Aviso.EstaVisible, _mover.Aviso.Mensaje).ShouldBe((true, error));
        _porCorregir.ShouldBe([campo]);

        _mover.Valor = "60.000";
        _mover.Aviso.EstaVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task Registrar_ErrorDelServicio_SeMuestraYSePuedeCorregir()
    {
        _servicio.Error = "No puede sacar más de lo que debe haber en el cajón.";
        await RegistrarAsync("500.000", "Otra cosa");

        (_mover.Aviso.Mensaje, _mover.SeRegistro, _registradas).ShouldBe((_servicio.Error, false, 0));
        (_mover.Valor, _mover.Motivo).ShouldBe(("500.000", "Otra cosa"));
        _porCorregir.ShouldBe([CampoDeMover.Valor]);

        _servicio.Error = null;
        await RegistrarAsync("50.000", "Otra cosa");
        _mover.SeRegistro.ShouldBeTrue();
    }

    private Task RegistrarAsync(string valor, string motivo, bool entra = false)
    {
        _mover.EsEntrada = entra;
        _mover.Valor = valor;
        _mover.Motivo = motivo;
        return _mover.RegistrarCommand.ExecuteAsync(null);
    }
}
