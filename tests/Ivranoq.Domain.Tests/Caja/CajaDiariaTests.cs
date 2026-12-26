using Ivranoq.Domain.Caja;
using Ivranoq.Domain.Common;

namespace Ivranoq.Domain.Tests.Caja;

public sealed class CajaDiariaTests
{
    private const string DemasiadoGrande = "El valor es demasiado grande. Revíselo.";

    private static readonly DateTime Ahora = new(2026, 12, 22, 8, 15, 0);
    private static readonly DateTime AlCerrar = new(2026, 12, 22, 19, 30, 0);
    private static readonly DateTime Manana = new(2026, 12, 23, 0, 5, 0);
    private static readonly DateOnly Hoy = new(2026, 12, 22);
    private static readonly Money Base = Money.De(100_000m);
    private static readonly Money PasadoElMaximo = Money.De(Money.MaximoRegistrable.Valor + 1m);

    private static readonly CuentaDeCaja Cuenta = CuentaDeCaja.De(
        Base, [new HechoDeCaja(Ahora, RubroDeCaja.Ventas, Money.De(330_000m))]);

    private static readonly CuentaDeCaja ConCentavos = CuentaDeCaja.De(
        Base, [new HechoDeCaja(Ahora, RubroDeCaja.Ventas, Money.De(328_000.50m))]);

    private static CajaDiaria Abierta() => CajaDiaria.Abrir(Base, Ahora).Valor;

    private static CajaDiaria Cerrada(decimal contado = 430_000m, string? nota = null)
    {
        var caja = Abierta();
        caja.Cerrar(Cuenta, Money.De(contado), nota, AlCerrar).EsExitoso.ShouldBeTrue();
        return caja;
    }

    private static Resultado<MovimientoDeCaja> Mover(
        CajaDiaria caja, TipoDeMovimientoDeCaja tipo, decimal valor, string? motivo = "Consignación", DateTime? ahora = null) =>
        caja.Mover(tipo, Money.De(valor), motivo, esperado: Base, ahora ?? Ahora);

    [Fact]
    public void Abrir_EmpiezaAbiertaEnElDiaDeHoy()
    {
        var caja = Abierta();

        caja.Dia.ShouldBe(Hoy);
        caja.Base.ShouldBe(Base);
        caja.Abierta.ShouldBe(Ahora);
        caja.Movimientos.ShouldBeEmpty();
        ComprobarQueEstaAbierta(caja);
    }

    [Fact]
    public void Abrir_ConCero_SePuede() => CajaDiaria.Abrir(Money.Cero, Ahora).Valor.Base.ShouldBe(Money.Cero);

    [Fact]
    public void Abrir_ConNegativo_Falla() =>
        CajaDiaria.Abrir(Money.De(-1m), Ahora).Error.ShouldBe("La plata para empezar no puede ser negativa.");

    [Fact]
    public void Abrir_PasadoElMaximo_Falla()
    {
        CajaDiaria.Abrir(Money.MaximoRegistrable, Ahora).EsExitoso.ShouldBeTrue();
        CajaDiaria.Abrir(PasadoElMaximo, Ahora).Error.ShouldBe(DemasiadoGrande);
    }

    [Theory]
    [InlineData(TipoDeMovimientoDeCaja.Entrada, RubroDeCaja.Entradas, 30_000)]
    [InlineData(TipoDeMovimientoDeCaja.Retiro, RubroDeCaja.Retiros, -30_000)]
    public void Mover_GuardaElValorPositivoYSuHechoLlevaElSigno(TipoDeMovimientoDeCaja tipo, RubroDeCaja rubro, int conSigno)
    {
        var caja = Abierta();

        var movimiento = Mover(caja, tipo, 30_000m, "  Cambio en monedas ").Valor;

        caja.Movimientos.ShouldBe([movimiento]);
        movimiento.CajaId.ShouldBe(caja.Id);
        movimiento.Tipo.ShouldBe(tipo);
        movimiento.Valor.ShouldBe(Money.De(30_000m));
        movimiento.ComoHecho().ShouldBe(new HechoDeCaja(Ahora, rubro, Money.De(conSigno), Detalle: "Cambio en monedas"));
    }

    [Fact]
    public void Mover_SacarTodoLoQueHay_SePuede() =>
        Mover(Abierta(), TipoDeMovimientoDeCaja.Retiro, 100_000m).EsExitoso.ShouldBeTrue();

    [Fact]
    public void Mover_SacarMasDeLoQueHay_Falla() =>
        ComprobarQueNoMueve(
            Abierta(), TipoDeMovimientoDeCaja.Retiro, 100_001m, "No puede sacar más de lo que debe haber en el cajón.");

    [Fact]
    public void Mover_MeterMasDeLoQueHay_SePuede() =>
        Mover(Abierta(), TipoDeMovimientoDeCaja.Entrada, 100_001m).EsExitoso.ShouldBeTrue();

    [Theory]
    [InlineData(0)]
    [InlineData(-5_000)]
    public void Mover_SinValorPositivo_Falla(int valor) =>
        ComprobarQueNoMueve(Abierta(), TipoDeMovimientoDeCaja.Entrada, valor, "El valor debe ser mayor que cero.");

    [Fact]
    public void Mover_PasadoElMaximo_Falla() =>
        ComprobarQueNoMueve(Abierta(), TipoDeMovimientoDeCaja.Entrada, PasadoElMaximo.Valor, DemasiadoGrande);

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Mover_SinMotivo_Falla(string? motivo) =>
        ComprobarQueNoMueve(Abierta(), TipoDeMovimientoDeCaja.Entrada, 5_000m, "Escriba el motivo.", motivo);

    [Fact]
    public void Mover_ConMotivoLargo_Falla()
    {
        string enElTope = new('a', MovimientoDeCaja.LongitudMaximaMotivo);

        Mover(Abierta(), TipoDeMovimientoDeCaja.Entrada, 5_000m, $" {enElTope} ").EsExitoso.ShouldBeTrue();
        ComprobarQueNoMueve(
            Abierta(), TipoDeMovimientoDeCaja.Entrada, 5_000m, "El motivo no puede tener más de 120 caracteres.", enElTope + "a");
    }

    [Fact]
    public void Mover_EnUnaCajaCerrada_Falla() =>
        ComprobarQueNoMueve(Cerrada(), TipoDeMovimientoDeCaja.Entrada, 5_000m, "La caja está cerrada.");

    [Fact]
    public void Mover_EnLaCajaDeAyer_Falla() =>
        ComprobarQueNoMueve(
            Abierta(), TipoDeMovimientoDeCaja.Entrada, 5_000m, "Esa caja es de otro día. Ciérrela y abra la de hoy.", ahora: Manana);

    [Fact]
    public void Mover_UnTipoQueNoExiste_EsUnErrorDePrograma() =>
        Should.Throw<ArgumentOutOfRangeException>(() => Mover(Abierta(), (TipoDeMovimientoDeCaja)9, 5_000m));

    [Fact]
    public void Cerrar_SiCuadra_NoPideNota()
    {
        var caja = Cerrada(nota: "  ");

        caja.EstaCerrada.ShouldBeTrue();
        caja.Diferencia.ShouldBe(Money.Cero);
        caja.Nota.ShouldBeNull();
    }

    [Fact]
    public void Cerrar_SiCuadraConNota_LaGuarda() => Cerrada(nota: " Todo bien ").Nota.ShouldBe("Todo bien");

    [Theory]
    [InlineData(429_000, null)]
    [InlineData(431_000, "  ")]
    public void Cerrar_ConDiferenciaSinNota_Falla(int contado, string? nota) =>
        ComprobarQueNoCierra(Money.De(contado), nota, "No cuadra: escriba qué pasó.");

    [Theory]
    [InlineData(425_000, -5_000)]
    [InlineData(432_000, 2_000)]
    public void Cerrar_ConDiferenciaYNota_DiceCuantoFaltaOSobra(int contado, int diferencia)
    {
        var caja = Cerrada(contado, " Un vuelto mal dado ");

        caja.Diferencia.ShouldBe(Money.De(diferencia));
        caja.Nota.ShouldBe("Un vuelto mal dado");
    }

    // En el cajón no hay centavos: la pantalla muestra 428.001 y eso es lo que se cuenta.
    [Fact]
    public void Cerrar_ConCentavosEnLoEsperado_CuadraConLoQueSeVe()
    {
        var caja = Abierta();

        caja.Cerrar(ConCentavos, Money.De(428_001m), null, AlCerrar).EsExitoso.ShouldBeTrue();

        caja.Diferencia.ShouldBe(Money.Cero);
        caja.Contado.ShouldBe(Money.De(428_001m));
        caja.Cierre!.Esperado.ShouldBe(Money.De(428_000.50m));
    }

    [Fact]
    public void Cerrar_ConCentavosEnLoEsperado_UnPesoMenosPideNota()
    {
        var caja = Abierta();

        caja.Cerrar(ConCentavos, Money.De(428_000m), null, AlCerrar).Error.ShouldBe("No cuadra: escriba qué pasó.");
        caja.Cerrar(ConCentavos, Money.De(428_000m), "Faltó un peso", AlCerrar).EsExitoso.ShouldBeTrue();

        caja.Diferencia.ShouldBe(Money.De(-1m));
    }

    [Fact]
    public void Mover_ConCentavosEnLoEsperado_DejaSacarLoQueSeVe()
    {
        var caja = Abierta();

        caja.Mover(TipoDeMovimientoDeCaja.Retiro, Money.De(428_002m), "Consignación", ConCentavos.Esperado, Ahora).Error
            .ShouldBe("No puede sacar más de lo que debe haber en el cajón.");
        caja.Mover(TipoDeMovimientoDeCaja.Retiro, Money.De(428_001m), "Consignación", ConCentavos.Esperado, Ahora).Valor.Valor
            .ShouldBe(Money.De(428_001m));
    }

    [Fact]
    public void Cerrar_GuardaLaCuentaDeEseMomento()
    {
        var caja = Cerrada();

        caja.Cierre.ShouldBe(Cuenta);
        caja.Contado.ShouldBe(Money.De(430_000m));
        caja.Cerrada.ShouldBe(AlCerrar);
    }

    [Fact]
    public void Cerrar_LaDeAyer_SePuede()
    {
        var caja = Abierta();

        caja.Cerrar(Cuenta, Cuenta.Esperado, null, Manana).EsExitoso.ShouldBeTrue();

        caja.Dia.ShouldBe(Hoy);
        caja.Cerrada.ShouldBe(Manana);
    }

    [Fact]
    public void Cerrar_ContadoNegativo_Falla() =>
        ComprobarQueNoCierra(Money.De(-1m), "Nota", "Lo contado no puede ser negativo.");

    [Fact]
    public void Cerrar_ContadoPasadoElMaximo_Falla() => ComprobarQueNoCierra(PasadoElMaximo, "Nota", DemasiadoGrande);

    [Fact]
    public void Cerrar_ConLaCuentaDeOtraBase_EsUnErrorDePrograma()
    {
        var caja = Abierta();
        var deOtraCaja = Cuenta with { Base = Money.De(80_000m) };

        Should.Throw<ArgumentException>(() => caja.Cerrar(deOtraCaja, deOtraCaja.Esperado, null, AlCerrar));

        ComprobarQueEstaAbierta(caja);
    }

    [Fact]
    public void Cerrar_ConNotaLarga_Falla()
    {
        string enElTope = new('a', CajaDiaria.LongitudMaximaNota);

        Cerrada(nota: $" {enElTope} ").Nota.ShouldBe(enElTope);
        ComprobarQueNoCierra(Cuenta.Esperado, enElTope + "a", "La nota no puede tener más de 200 caracteres.");
    }

    [Fact]
    public void Cerrar_DosVeces_FallaYConservaElPrimerCierre()
    {
        var caja = Cerrada();

        caja.Cerrar(Cuenta, Money.De(1m), "Otra vez", Manana).Error.ShouldBe("La caja ya está cerrada.");

        caja.Contado.ShouldBe(Money.De(430_000m));
        caja.Cerrada.ShouldBe(AlCerrar);
        caja.Nota.ShouldBeNull();
    }

    [Fact]
    public void Reabrir_ElMismoDia_BorraLoContadoYLaCuenta()
    {
        var caja = Cerrada(425_000m, "Faltó un billete");

        caja.Reabrir(Hoy).EsExitoso.ShouldBeTrue();

        ComprobarQueEstaAbierta(caja);
        caja.Base.ShouldBe(Base);
        caja.Abierta.ShouldBe(Ahora);
    }

    [Fact]
    public void Reabrir_AlDiaSiguiente_Falla()
    {
        var caja = Cerrada();

        caja.Reabrir(Hoy.AddDays(1)).Error.ShouldBe("Solo se puede volver a abrir la caja de hoy.");

        caja.EstaCerrada.ShouldBeTrue();
        caja.Cierre.ShouldBe(Cuenta);
    }

    [Fact]
    public void Reabrir_SiNoEstaCerrada_Falla() => Abierta().Reabrir(Hoy).Error.ShouldBe("La caja no está cerrada.");

    [Fact]
    public void CerrarOtraVez_TrasReabrir_SePuede()
    {
        var caja = Cerrada(425_000m, "Faltó un billete");
        caja.Reabrir(Hoy);
        Mover(caja, TipoDeMovimientoDeCaja.Entrada, 20_000m).EsExitoso.ShouldBeTrue();
        var otraCuenta = Cuenta with { Entradas = Money.De(20_000m) };

        caja.Cerrar(otraCuenta, Money.De(450_000m), null, AlCerrar.AddHours(1)).EsExitoso.ShouldBeTrue();

        caja.Cierre.ShouldBe(otraCuenta);
        caja.Diferencia.ShouldBe(Money.Cero);
        caja.Nota.ShouldBeNull();
        caja.Cerrada.ShouldBe(AlCerrar.AddHours(1));
    }

    private static void ComprobarQueNoMueve(
        CajaDiaria caja,
        TipoDeMovimientoDeCaja tipo,
        decimal valor,
        string error,
        string? motivo = "Consignación",
        DateTime? ahora = null)
    {
        Mover(caja, tipo, valor, motivo, ahora).Error.ShouldBe(error);
        caja.Movimientos.ShouldBeEmpty();
    }

    private static void ComprobarQueNoCierra(Money contado, string? nota, string error)
    {
        var caja = Abierta();
        caja.Cerrar(Cuenta, contado, nota, AlCerrar).Error.ShouldBe(error);
        ComprobarQueEstaAbierta(caja);
    }

    private static void ComprobarQueEstaAbierta(CajaDiaria caja)
    {
        caja.EstaCerrada.ShouldBeFalse();
        caja.Cerrada.ShouldBeNull();
        caja.Contado.ShouldBeNull();
        caja.Nota.ShouldBeNull();
        caja.Cierre.ShouldBeNull();
        caja.Diferencia.ShouldBeNull();
    }
}
