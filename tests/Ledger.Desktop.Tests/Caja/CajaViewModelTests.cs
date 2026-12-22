using Ledger.Desktop.Caja;
using Ledger.Domain.Caja;
using Ledger.Domain.Common;
using static Ledger.Desktop.Tests.Caja.CajaDePrueba;

namespace Ledger.Desktop.Tests.Caja;

public sealed class CajaViewModelTests
{
    [Fact]
    public async Task ConUnaSinCerrar_PideCerrarlaPrimero()
    {
        var caja = await CargarAsync(SinCerrar());

        caja.ViewModel.Vista.ShouldBe(VistaDeCaja.SinCerrar);
        caja.ViewModel.Subtitulo.ShouldBe("Martes 22 de diciembre, sin abrir");
        caja.ViewModel.TituloDeLaSinCerrar.ShouldBe("La caja del lunes 21 quedó sin cerrar");
        caja.ViewModel.QueHacerConLaSinCerrar.ShouldBe(
            "Debía haber $\u00a0512.000. Cuente el cajón y ciérrela para poder abrir la de hoy.");
        caja.ViewModel.Indicacion.ShouldBe("Primero cierre la caja del lunes 21. Mientras tanto puede seguir vendiendo.");

        // Esa ya está arriba: entre los últimos días sobraría.
        caja.ViewModel.UltimosDias.ShouldNotContain(d => d.Dia == "Lunes 21");

        await caja.ViewModel.AbrirCommand.ExecuteAsync(null);
        caja.Servicio.Abiertas.ShouldBeEmpty();
    }

    // Con más de cuatro semanas, "lunes 2" podría ser de cualquier mes.
    [Fact]
    public async Task ConUnaSinCerrarDeHaceMeses_DiceElMes()
    {
        var caja = await CargarAsync(SinAbrir() with { SinCerrar = Dia(1, 512_000m) with { Dia = new DateOnly(2026, 11, 2) } });

        caja.ViewModel.TituloDeLaSinCerrar.ShouldBe("La caja del lunes 2 de noviembre quedó sin cerrar");
    }

    [Fact]
    public async Task SinCaja_ProponeLaBaseAnterior()
    {
        var caja = await CargarAsync(SinAbrir());

        caja.ViewModel.Vista.ShouldBe(VistaDeCaja.SinAbrir);
        caja.ViewModel.Subtitulo.ShouldBe("Martes 22 de diciembre, sin abrir");
        caja.ViewModel.Base.ShouldBe("100.000");
        caja.ViewModel.ConCuantoEmpezo.ShouldBe("Ayer empezó con $\u00a0100.000.");
        caja.ViewModel.Indicacion.ShouldBe("Cuente lo que hay en el cajón para dar vueltas.");
        caja.ViewModel.EfectivoPrevio.ShouldBeEmpty();
        caja.ViewModel.UltimosDias.Select(d => (d.Dia, d.Estado.Texto)).ShouldBe(
        [
            ("Lunes 21", "Cuadró"),
            ("Sábado 19", "Faltaron $ 5.000"),
            ("Viernes 18", "Sobraron $ 2.000"),
            ("Jueves 17", "Sin caja"),
            ("Miércoles 16", "Cuadró"),
        ]);
        caja.Servicio.Historiales.ShouldBe([(Hoy.AddDays(-27), Hoy.AddDays(-1))]);
    }

    [Fact]
    public async Task SinNingunaCajaAntes_ElCampoVaVacio()
    {
        var caja = new CajaDePrueba(SinAbrir() with { BaseSugerida = null });
        caja.Servicio.Historial = new([], []);
        await caja.ViewModel.CargarAsync();

        caja.ViewModel.Base.ShouldBeEmpty();
        caja.ViewModel.ConCuantoEmpezo.ShouldBeEmpty();
        caja.ViewModel.UltimosDias.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(19, "El sábado 19 empezó con $\u00a0100.000.")]
    [InlineData(null, "La última vez empezó con $\u00a0100.000.")]
    public async Task LaBaseAnterior_DiceDeCuandoEs(int? dia, string esperado)
    {
        var caja = new CajaDePrueba();
        caja.Servicio.Historial = new(dia is int d ? [Cerrada(d, 566_000m, 566_000m)] : [], []);
        await caja.ViewModel.CargarAsync();

        caja.ViewModel.ConCuantoEmpezo.ShouldBe(esperado);
    }

    [Fact]
    public async Task SinCaja_ConVentasHoy_AvisaQueQuedanIncluidas()
    {
        var caja = await CargarAsync(SinAbrir(Hechos[^1], Hechos[^2]));

        caja.ViewModel.EfectivoPrevio.ShouldBe(
            "Hoy ya entraron $\u00a0213.000 en efectivo. Al abrir la caja quedan incluidos: no los cuente aquí.");
    }

    // Se anuló una venta de otro día antes de abrir: esa plata ya no está en el cajón que se cuenta.
    [Fact]
    public async Task SinCaja_ConPlataQueYaSalio_PideSumarla()
    {
        var caja = await CargarAsync(SinAbrir(Hechos[0]));

        caja.ViewModel.EfectivoPrevio.ShouldBe(
            "Hoy ya salieron $\u00a035.000 en efectivo. Al abrir la caja quedan incluidos: súmelos a lo que cuente.");
    }

    [Fact]
    public async Task Abierta_MuestraLaCuentaYLosHechos()
    {
        var caja = await CargarAsync(Abierta());

        caja.ViewModel.Vista.ShouldBe(VistaDeCaja.Abierta);
        caja.ViewModel.Subtitulo.ShouldBe("Abierta hoy a las 8:12 a.\u00a0m.");
        caja.ViewModel.Esperado.ShouldBe("$ 430.000");
        caja.ViewModel.Cuenta.Select(f => (f.Rubro, f.Detalle, f.Valor)).ShouldBe(
        [
            ("Empezó con", "", "$ 100.000"),
            ("Ventas", "4 en efectivo", "+$ 453.000"),
            ("Abonos", "", "+$ 50.000"),
            ("Gastos", "", "−$ 18.000"),
            ("Metió", "", "+$ 30.000"),
            ("Sacó", "", "−$ 150.000"),
            ("Devoluciones", "de otros días", "−$ 35.000"),
        ]);
        caja.ViewModel.OtrosPagos.Select(f => (f.Rubro, f.Valor)).ShouldBe(
            [("Transferencia", "$ 240.000"), ("Nequi", "$ 156.000"), ("Daviplata", "$ 62.000")]);
        caja.ViewModel.TotalDeOtrosPagos.ShouldBe("$ 458.000");
        caja.ViewModel.Hechos.Select(h => (h.Hora, h.Titulo, h.Detalle, h.Valor)).ShouldBe(
        [
            ("4:20 p.\u00a0m.", "Anulación en la venta N° 209", "Pago de otro día, de mostrador", "−$ 35.000"),
            ("4:05 p.\u00a0m.", "Metió plata", "Sencillo para dar vueltas", "+$ 30.000"),
            ("3:40 p.\u00a0m.", "Venta N° 219", "De mostrador", "+$ 178.000"),
            ("2:15 p.\u00a0m.", "Sacó plata", "Pago del aseo", "−$ 150.000"),
            ("12:30 p.\u00a0m.", "Venta N° 217", "De mostrador", "+$ 62.000"),
            ("11:45 a.\u00a0m.", "Bolsas impresas", "Gasto pagado con plata de la caja", "−$ 18.000"),
            ("11:10 a.\u00a0m.", "Abono de Carolina Ríos", "Venta N° 203", "+$ 50.000"),
            ("10:20 a.\u00a0m.", "Venta N° 215", "Luis Herrera", "+$ 124.000"),
            ("9:05 a.\u00a0m.", "Venta N° 214", "De mostrador", "+$ 89.000"),
            ("8:12 a.\u00a0m.", "Abrió la caja", "Plata para empezar", "$ 100.000"),
        ]);
        caja.ViewModel.Hechos.Where(h => h.EsDevolucion).ShouldBe([caja.ViewModel.Hechos[0]]);

        // Los días anteriores no se ven con la caja abierta: no hace falta leerlos.
        caja.Servicio.Historiales.ShouldBeEmpty();
    }

    [Fact]
    public async Task Hechos_LlevanLoQueVaQuedando()
    {
        var caja = await CargarAsync(Abierta());

        caja.ViewModel.Hechos.Select(h => h.Queda).ShouldBe(
        [
            "$ 430.000", "$ 465.000", "$ 435.000", "$ 257.000", "$ 407.000", "$ 345.000", "$ 363.000", "$ 313.000", "$ 189.000",
            "$ 100.000",
        ]);
        caja.ViewModel.Hechos[0].Lectura.ShouldBe(
            "4:20 p.\u00a0m., Anulación en la venta N° 209, Pago de otro día, de mostrador, devolución, salieron $ 35.000, van $ 430.000");
        caja.ViewModel.Hechos[^2].Lectura.ShouldBe("9:05 a.\u00a0m., Venta N° 214, De mostrador, entraron $ 89.000, van $ 189.000");
        caja.ViewModel.Hechos[^1].Lectura.ShouldBe("8:12 a.\u00a0m., Abrió la caja, Plata para empezar, $ 100.000");
    }

    // "4:45 p. m." debajo de "9:05 a. m." parecería un error. El subtítulo ya dice a qué hora se abrió.
    [Fact]
    public async Task AbiertaDespuesDeVender_LaAperturaNoDiceLaHora()
    {
        var caja = await CargarAsync(Abierta([Hechos[^1] with { Momento = A(8, 0) }]));

        caja.ViewModel.Hechos[^1].Hora.ShouldBeEmpty();
        caja.ViewModel.Hechos[^1].Lectura.ShouldBe("Abrió la caja, Plata para empezar, $ 100.000");
        caja.ViewModel.Hechos[0].Hora.ShouldBe("8:00 a.\u00a0m.");
    }

    [Fact]
    public async Task AnularElMismoDia_SeVeEnLaLista_YNoCuentaComoVenta()
    {
        var caja = await CargarAsync(Abierta(
        [
            new(A(12, 0), RubroDeCaja.Abonos, Money.De(-20_000m), EsAnulacion: true, NumeroDeVenta: 203),
            new(A(11, 0), RubroDeCaja.Ventas, Money.De(-89_000m), EsAnulacion: true, NumeroDeVenta: 214, Detalle: "Luis Herrera"),
            new(A(10, 30), RubroDeCaja.Abonos, Money.De(50_000m), NumeroDeVenta: 203),
            new(A(10, 0), RubroDeCaja.Ventas, Money.De(62_000m), NumeroDeVenta: 215),
            Hechos[^1],
        ]));

        caja.ViewModel.Cuenta[1].ShouldBe(new FilaDeCuenta("Ventas", "+$ 62.000", "1 en efectivo"));
        caja.ViewModel.Hechos.Take(3).Select(h => (h.Titulo, h.Detalle)).ShouldBe(
        [
            ("Anuló un abono a la venta N° 203", "De mostrador"),
            ("Anulación en la venta N° 214", "Luis Herrera"),
            ("Abono a la venta N° 203", "De mostrador"),
        ]);
        caja.ViewModel.Hechos.ShouldAllBe(h => !h.EsDevolucion);
    }

    [Fact]
    public async Task RubrosEnCero_NoSeMuestranSalvoLaBase()
    {
        var caja = await CargarAsync(Abierta([], baseInicial: 0m) with { OtrosPagos = [] });

        caja.ViewModel.Cuenta.ShouldBe([new FilaDeCuenta("Empezó con", "$ 0")]);
        caja.ViewModel.OtrosPagos.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(428_000, "Faltaron", "$ 2.000", TonoDelDia.Falta)]
    [InlineData(431_500, "Sobraron", "$ 1.500", TonoDelDia.Sobra)]
    [InlineData(430_000, "Cuadró", "$ 0", TonoDelDia.Cuadra)]
    public async Task Cerrada_MuestraElResultado(int contado, string rotulo, string diferencia, TonoDelDia tono)
    {
        var caja = await CargarAsync(CerradaHoy(contado));

        caja.ViewModel.Vista.ShouldBe(VistaDeCaja.Cerrada);
        caja.ViewModel.Subtitulo.ShouldBe("Martes 22 de diciembre, cerrada a las 7:15 p.\u00a0m.");
        caja.ViewModel.Cierre.ShouldBe(new ResultadoDelCierre(
            "$ 430.000", FormatearConPesos(contado), rotulo, diferencia, tono, "Nota: Di vueltas de más en la mañana", ""));
        caja.ViewModel.UltimosDias.Count.ShouldBe(5);
    }

    // En el cajón no hay centavos: se compara en pesos enteros, como al cerrar.
    [Fact]
    public void EstadoDelDia_ComparaEnPesosEnteros()
    {
        EstadoDelDia.De(Cerrada(20, 430_000.40m, 430_000m)).ShouldBe(new EstadoDelDia("Cuadró", TonoDelDia.Cuadra));
        EstadoDelDia.De(Dia(20, 430_000m)).ShouldBe(new EstadoDelDia("Sin cerrar", TonoDelDia.Neutro));
    }

    [Fact]
    public async Task CerradaConVentasDespues_LoDiceYOfreceReabrir()
    {
        var caja = await CargarAsync(CerradaHoy(
            despues: new HechoDeCaja(A(19, 40), RubroDeCaja.Ventas, Money.De(40_000m), NumeroDeVenta: 220)));
        caja.ViewModel.Cierre!.LoQueCambio.ShouldBe(
            "Con lo que cambió después de cerrar, debía haber $\u00a0470.000. Vuelva a abrirla y ciérrela contando otra vez.");
        caja.ViewModel.Cierre.Debia.ShouldBe("$ 430.000");
        caja.Servicio.AlHacer = _ => Abierta();

        await caja.ViewModel.ReabrirCommand.ExecuteAsync(null);

        caja.Dialogos.UltimoMensaje.ShouldNotBeNull().ShouldContain("Se borran lo que contó y la nota");
        caja.Servicio.Reabiertas.ShouldBe(1);
        caja.ViewModel.Vista.ShouldBe(VistaDeCaja.Abierta);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.30)]
    public async Task CerradaConUnCambioQueNoMueveElTotal_NoDaOtraCifra(double centavos)
    {
        var caja = await CargarAsync(CerradaHoy(despues:
        [
            new HechoDeCaja(A(19, 40), RubroDeCaja.Ventas, Money.De(40_000m), NumeroDeVenta: 220),
            new HechoDeCaja(A(19, 45), RubroDeCaja.Gastos, Money.De(-40_000m + (decimal)centavos), Detalle: "Bolsas"),
        ]));

        caja.ViewModel.Cierre!.LoQueCambio.ShouldBe(
            "Algo cambió después de cerrar. Si quiere que quede en la cuenta, vuelva a abrirla y ciérrela contando otra vez.");
    }

    private static string FormatearConPesos(int valor) => $"$ {valor:#,0}";

    private static async Task<CajaDePrueba> CargarAsync(Application.Caja.EstadoDeCaja estado)
    {
        var caja = new CajaDePrueba(estado);
        await caja.ViewModel.CargarAsync();
        return caja;
    }
}
