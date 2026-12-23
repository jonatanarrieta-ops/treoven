using Ledger.Application.Caja;
using Ledger.Desktop.Caja;
using Ledger.Domain.Caja;
using Ledger.Domain.Common;
using static Ledger.Desktop.Tests.Caja.CajaDePrueba;

namespace Ledger.Desktop.Tests.Caja;

public sealed class CerrarCajaViewModelTests : PruebasDeCierre
{
    [Fact]
    public void AlAbrir_NoHayNadaContadoNiFaltaNada()
    {
        _cierre.Billetes.Select(b => b.Valor).ShouldBe([100_000, 50_000, 20_000, 10_000, 5_000, 2_000]);
        _cierre.Monedas.Select(m => m.Valor).ShouldBe([1_000, 500, 200, 100, 50]);
        _cierre.Billetes.Concat(_cierre.Monedas).ShouldAllBe(d => d.Cantidad.Length == 0 && d.TextoDelSubtotal == "–");
        (_cierre.Dia, _cierre.Debe, _cierre.Contado).ShouldBe(("Martes 22 de diciembre", "$ 430.000", "–"));
        (_cierre.Resultado, _cierre.PideNota, _cierre.AdvertenciaAlCerrar).ShouldBe((null, false, null));
        _cierre.Pie.ShouldBe("Hoy todavía podrá volver a abrirla. Desde mañana ya no se puede cambiar.");
        _cierre.EfectivoDespues.ShouldBeEmpty();
    }

    [Fact]
    public async Task SiSobra_LoDiceYPideNota()
    {
        Contar(4, 0, 2);

        _cierre.Resultado.ShouldNotBeNull().Lectura.ShouldBe("Sobran $ 10.000");
        _cierre.Resultado.Tono.ShouldBe(TonoDelDia.Sobra);

        _cierre.Nota = "Un cliente no recibió las vueltas";
        await _cierre.CerrarCommand.ExecuteAsync(null);
        _servicio.Cierres.ShouldBe([(IdDeHoy, 430_000m, 440_000m, "Un cliente no recibió las vueltas")]);
    }

    [Fact]
    public async Task SiCuadra_NoPideNota()
    {
        bool cerrada = false;
        _cierre.Cerrada += (_, _) => cerrada = true;

        // Lo que se alcanzó a escribir cuando no cuadraba ya no se ve: no se guarda sin que se sepa.
        Contar(4);
        _cierre.Nota = "Falta un billete";
        Contar(4, 0, 1, 1);
        (_cierre.Resultado!.Lectura, _cierre.Resultado.Tono, _cierre.PideNota).ShouldBe(("Cuadra", TonoDelDia.Cuadra, false));
        await _cierre.CerrarCommand.ExecuteAsync(null);

        _servicio.Cierres.ShouldBe([(IdDeHoy, 430_000m, 430_000m, null)]);
        (_cierre.SeCerro, cerrada, _cierre.AdvertenciaAlCerrar).ShouldBe((true, true, null));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ConDiferenciaSinNota_NoDejaCerrar(string nota)
    {
        var enfocados = Enfocados();
        Contar(4);
        _cierre.Nota = nota;

        await _cierre.CerrarCommand.ExecuteAsync(null);

        _servicio.Cierres.ShouldBeEmpty();
        (_cierre.Aviso.EstaVisible, _cierre.Aviso.Mensaje).ShouldBe((true, "No cuadra: escriba qué pasó."));
        enfocados.ShouldBe([CampoDeCierre.Nota]);

        _cierre.Nota = "D";
        _cierre.Aviso.EstaVisible.ShouldBeFalse();
    }

    // Con el cajón vacío hay que decirlo: sin contar nada no se sabe si está vacío o si se olvidó.
    [Theory]
    [InlineData(false, CampoDeCierre.Casillas, "Cuente lo que hay en el cajón. Si está vacío, escriba 0 en una casilla.")]
    [InlineData(true, CampoDeCierre.Total, "Escriba cuánto contó, por ejemplo 428.000. Si el cajón está vacío, escriba 0.")]
    public async Task SinContarNada_NoCierra(bool soloElTotal, CampoDeCierre campo, string mensaje)
    {
        var enfocados = Enfocados();
        _cierre.SoloElTotal = soloElTotal;

        await _cierre.CerrarCommand.ExecuteAsync(null);

        _servicio.Cierres.ShouldBeEmpty();
        _cierre.Aviso.Mensaje.ShouldBe(mensaje);
        enfocados.ShouldBe([campo]);
    }

    [Fact]
    public async Task ConUnCero_ElCajonEstaVacio()
    {
        _cierre.Billetes[0].Cantidad = "0";

        (_cierre.Contado, _cierre.Resultado!.Lectura).ShouldBe(("$ 0", "Faltan $ 430.000"));
        _cierre.Nota = "Se llevaron todo al banco";
        await _cierre.CerrarCommand.ExecuteAsync(null);
        _servicio.Cierres.Single().Contado.ShouldBe(0m);
    }

    [Theory]
    [InlineData(89_000, 89_000, "Hoy ya entraron $\u00a089.000 en efectivo. No los cuente: son de la caja de hoy.")]
    [InlineData(0, 150_000, "Después de ese día entraron $\u00a0150.000 en efectivo. No los cuente: no son de esta caja.")]
    [InlineData(89_000, 239_000, "Después de ese día entraron $\u00a0239.000 en efectivo. No los cuente: no son de esta caja.")]
    [InlineData(89_000, 39_000, "Después de ese día entraron $\u00a039.000 en efectivo. No los cuente: no son de esta caja.")]
    [InlineData(-18_000, -18_000, "Después de ese día salieron $\u00a018.000 en efectivo. Súmelos a lo que cuente.")]
    [InlineData(89_000, -11_000, "Después de ese día salieron $\u00a011.000 en efectivo. Súmelos a lo que cuente.")]
    [InlineData(0, 0, "")]
    [InlineData(89_000, 0, "")]
    public void CajaDeOtroDia_AvisaDeLaPlataQueEntroDespues(int deHoy, int despues, string aviso)
    {
        _cierre.Mostrar(Dia(21, 512_000m), SinAbrir(Venta(deHoy)) with { EfectivoDespues = despues });

        _cierre.EfectivoDespues.ShouldBe(aviso);
        (_cierre.Dia, _cierre.Debe).ShouldBe(("Lunes 21 de diciembre", "$ 512.000"));
        _cierre.Pie.ShouldBe("Es de un día que ya pasó: al cerrarla no se puede cambiar.");
    }

    [Fact]
    public async Task SiCambioLoEsperadoAlCerrar_MuestraLaNuevaCuentaYNoCierra()
    {
        Contar(1, 3, 6, 3, 3, 4, 3, 3, 2, 1, 0);
        _cierre.Nota = "Di vueltas de más";
        CambiarLoEsperado(428_000m);

        await _cierre.CerrarCommand.ExecuteAsync(null);

        _cierre.SeCerro.ShouldBeFalse();
        (_cierre.Debe, _cierre.Contado, _cierre.Resultado!.Lectura).ShouldBe(("$ 428.000", "$ 428.000", "Cuadra"));
        (_cierre.Aviso.EstaVisible, _cierre.Aviso.Mensaje).ShouldBe((true, ServicioDeCaja.CambioLoEsperado));
        _cierre.Billetes.Select(b => b.Cantidad).ShouldBe(["1", "3", "6", "3", "3", "4"]);
        _cierre.Nota.ShouldBe("Di vueltas de más");

        // El segundo toque de un doble clic no la cierra con una cifra que nadie alcanzó a leer.
        _servicio.Error = null;
        await _cierre.CerrarCommand.ExecuteAsync(null);
        _cierre.SeCerro.ShouldBeFalse();

        _reloj.Pasado = TimeSpan.FromSeconds(2);
        await _cierre.CerrarCommand.ExecuteAsync(null);
        _servicio.Cierres.Select(c => (c.Esperado, c.Nota)).ShouldBe([(430_000m, "Di vueltas de más"), (428_000m, null)]);
        _cierre.SeCerro.ShouldBeTrue();
    }

    [Fact]
    public async Task CerrarConDobleClic_CierraUna()
    {
        var espera = new TaskCompletionSource();
        _servicio.Espera = espera.Task;
        Contar(4, 0, 1, 1);

        var primera = _cierre.CerrarCommand.ExecuteAsync(null);
        _cierre.Cerrando.ShouldBeTrue();
        var segunda = _cierre.CerrarCommand.ExecuteAsync(null);
        espera.SetResult();
        await Task.WhenAll(primera, segunda);
        await _cierre.CerrarCommand.ExecuteAsync(null);

        _servicio.Cierres.ShouldHaveSingleItem();
        (_cierre.SeCerro, _cierre.Cerrando).ShouldBe((true, false));
    }

    // Se prometió que hoy se podría volver a abrir: pasada la medianoche ya no es verdad.
    [Fact]
    public async Task SiPasaLaMedianocheMientrasCuenta_LoDiceAntesDeCerrar()
    {
        Contar(4, 0, 1, 1);
        _reloj.Ahora = _reloj.Ahora.AddHours(6);
        _servicio.Estado = SinAbrir(Venta(89_000m))
            with { Hoy = Hoy.AddDays(1), SinCerrar = _servicio.Estado.DeHoy, EfectivoDespues = 89_000m };

        await _cierre.CerrarCommand.ExecuteAsync(null);

        _servicio.Cierres.ShouldBeEmpty();
        _cierre.Aviso.Mensaje.ShouldBe("Ya es otro día: al cerrarla no se podrá cambiar. Revise y ciérrela otra vez.");
        _cierre.Pie.ShouldBe("Es de un día que ya pasó: al cerrarla no se puede cambiar.");
        _cierre.EfectivoDespues.ShouldStartWith("Hoy ya entraron $\u00a089.000");
        _cierre.Contado.ShouldBe("$ 430.000");

        _reloj.Pasado = TimeSpan.FromSeconds(2);
        await _cierre.CerrarCommand.ExecuteAsync(null);
        _cierre.SeCerro.ShouldBeTrue();
    }

    // Al volver a leer también cambia lo que no hay que contar.
    [Fact]
    public async Task SiCambioLoEsperadoDeUnaPasada_ActualizaLoQueEntroDespues()
    {
        _servicio.Estado = SinCerrar() with { EfectivoDespues = 150_000m };
        _cierre.Mostrar(_servicio.Estado.SinCerrar!, _servicio.Estado);
        (_cierre.SoloElTotal, _cierre.Total) = (true, "512.000");
        _servicio.Error = ServicioDeCaja.CambioLoEsperado;
        _servicio.Estado = _servicio.Estado with { EfectivoDespues = 170_000m };

        await _cierre.CerrarCommand.ExecuteAsync(null);

        _cierre.EfectivoDespues.ShouldStartWith("Después de ese día entraron $\u00a0170.000");
    }

    [Fact]
    public async Task SiElServicioLoRechaza_LoDiceYSePuedeSeguir()
    {
        var enfocados = Enfocados();
        _servicio.Error = "El valor es demasiado grande. Revíselo.";
        _cierre.SoloElTotal = true;
        (_cierre.Total, _cierre.Nota) = ("999.999.999.999.999", "Prueba");

        await _cierre.CerrarCommand.ExecuteAsync(null);

        (_cierre.Aviso.Mensaje, _cierre.Cerrando, _cierre.SeCerro).ShouldBe((_servicio.Error, false, false));
        enfocados.ShouldBe([CampoDeCierre.Total]);
    }

    [Fact]
    public async Task ConUnaFallaInesperada_SePuedeSeguir()
    {
        _servicio.Excepcion = new InvalidOperationException("base dañada");
        Contar(4, 0, 1, 1);

        await Should.ThrowAsync<InvalidOperationException>(() => _cierre.CerrarCommand.ExecuteAsync(null));

        (_cierre.Cerrando, _cierre.SeCerro).ShouldBe((false, false));
    }

    [Fact]
    public void ConAlgoContado_AdvierteAlSalir()
    {
        _cierre.Monedas[0].Cantidad = "3";
        _cierre.AdvertenciaAlCerrar.ShouldBe("¿Salir sin cerrar la caja? Lo que contó no se guardará.");

        _cierre.Monedas[0].Cantidad = string.Empty;
        _cierre.AdvertenciaAlCerrar.ShouldBeNull();
        _cierre.Total = "5000";
        _cierre.AdvertenciaAlCerrar.ShouldNotBeNull();
    }

    private static HechoDeCaja Venta(decimal valor) => new(A(9, 5), RubroDeCaja.Ventas, Money.De(valor));

    private void CambiarLoEsperado(decimal esperado)
    {
        _servicio.Error = ServicioDeCaja.CambioLoEsperado;
        _servicio.Estado = _servicio.Estado with
        {
            DeHoy = _servicio.Estado.DeHoy! with { Cuenta = CuentaDeCaja.De(Money.De(esperado), []) },
        };
    }
}
