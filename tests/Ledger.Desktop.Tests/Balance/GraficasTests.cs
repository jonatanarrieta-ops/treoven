using System.Globalization;
using Ledger.Application.Balance;
using Ledger.Desktop.Balance;
using Ledger.Desktop.Common;
using Ledger.Domain.Balance;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Tests.Balance;

public sealed class GraficasTests
{
    private const double Tolerancia = 0.0001;
    private static readonly DateOnly Hoy = new(2026, 12, 15);

    public GraficasTests() => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");

    [Fact]
    public void Cascada_ConGanancia_BajaDeLoVendidoALoQueQuedo()
    {
        var pasos = Graficas.Cascada(Indicadores(4_860_000m, 96_000m, 2_610_000m, 1_120_000m, 186_000m));

        pasos.Select(p => (p.Nombre, p.Monto, p.Clase)).ShouldBe(
        [
            ("Ventas", "$ 4.860.000", ClaseDeEscalon.Suma),
            ("Comisiones", "−$ 96.000", ClaseDeEscalon.Resta),
            ("Costo de lo vendido", "−$ 2.610.000", ClaseDeEscalon.Resta),
            ("Ganancia sin gastos", "$ 2.154.000", ClaseDeEscalon.Subtotal),
            ("Gastos fijos", "−$ 1.120.000", ClaseDeEscalon.Resta),
            ("Gastos variables", "−$ 186.000", ClaseDeEscalon.Resta),
            ("Le quedaron", "$ 848.000", ClaseDeEscalon.Resultado),
        ]);
        Medidas(pasos, 4_860_000).ShouldBe(
        [
            (0, 4_860_000), (4_764_000, 96_000), (2_154_000, 2_610_000), (0, 2_154_000), (1_034_000, 1_120_000), (848_000, 186_000),
            (0, 848_000),
        ]);
        pasos.ShouldAllBe(p => !p.Negativo);
        pasos[^1].Lectura.ShouldBe("Le quedaron: $ 848.000");
    }

    [Fact]
    public void Cascada_ConPerdida_ElResultadoEmpiezaALaIzquierdaDelCero()
    {
        var pasos = Graficas.Cascada(Indicadores(1_000_000m, 0m, 600_000m, 495_000m, 0m));

        double cero = pasos[0].Inicio;
        cero.ShouldBe(95_000d / 1_095_000, Tolerancia);
        var resultado = pasos[^1];
        (resultado.Nombre, resultado.Monto, resultado.Negativo).ShouldBe(("Pérdida", "−$ 95.000", true));
        resultado.Inicio.ShouldBe(0);
        (resultado.Inicio + resultado.Ancho).ShouldBe(cero, Tolerancia);
        pasos.SkipLast(1).ShouldAllBe(p => !p.Negativo);
        EstanDentro(pasos);
    }

    // Costó más de lo que se vendió: ya va perdiendo antes de los gastos.
    [Fact]
    public void Cascada_VendiendoPorDebajoDelCosto_MarcaTambienElSubtotal()
    {
        var pasos = Graficas.Cascada(Indicadores(1_000_000m, 50_000m, 1_200_000m, 100_000m, 30_000m));

        pasos.Where(p => p.Negativo).Select(p => p.Monto).ShouldBe(["−$ 250.000", "−$ 380.000"]);
        EstanDentro(pasos);
    }

    [Fact]
    public void Cascada_SoloConGastos_NoSeSaleDelDibujo()
    {
        var pasos = Graficas.Cascada(Indicadores(0m, 0m, 0m, 300_000m, 100_000m));

        pasos[0].Ancho.ShouldBe(0);
        (pasos[^1].Inicio, pasos[^1].Ancho, pasos[^1].Monto).ShouldBe((0d, 1d, "−$ 400.000"));
        EstanDentro(pasos);
    }

    [Fact]
    public void Cascada_SinMovimientos_TodosLosAnchosSonCero()
    {
        var pasos = Graficas.Cascada(Indicadores(0m, 0m, 0m, 0m, 0m));

        pasos.Count.ShouldBe(7);
        pasos.ShouldAllBe(p => p.Ancho == 0 && p.Inicio == 0 && p.Monto == "$ 0");
    }

    // Lo que se ve tiene que dar si alguien lo suma a mano.
    [Theory]
    [InlineData(1_000_000.50, 50_000.49, 300_000.50, 400_000.50, 30_000.50)]
    [InlineData(500_000.40, 0.50, 600_000.50, 1_000.50, 99.49)]
    public void Cascada_ConCentavos_LasFilasQueSeVenSumanElResultadoQueSeVe(
        double ventas, double comisiones, double costo, double fijos, double variables)
    {
        var pasos = Graficas.Cascada(
            Indicadores((decimal)ventas, (decimal)comisiones, (decimal)costo, (decimal)fijos, (decimal)variables).EnPesos());

        decimal[] vistos = [.. pasos.Select(p => Leer(p.Monto))];
        pasos.ShouldAllBe(p => !p.Monto.Contains(','));
        vistos[..3].Sum().ShouldBe(vistos[3]);
        vistos[3..6].Sum().ShouldBe(vistos[6]);
    }

    [Theory]
    [InlineData(4_860_000, 848_000, 17, "ganó $ 17", false)]
    [InlineData(1_000_000, -95_000, 9, "perdió $ 9", true)]
    [InlineData(1_000_000, -1_500_000, 100, "perdió $ 150", true)]
    [InlineData(1_000_000, 5_000, 0, "ganó menos de $ 1", false)]
    [InlineData(1_000_000, -5_000, 0, "perdió menos de $ 1", true)]
    [InlineData(1_000_000, 0, 0, "ganó $ 0", false)]
    [InlineData(1_000_000, 1_000_000, 100, "ganó $ 100", false)]
    [InlineData(10, -999_999_999_999, 100, "perdió $ 9.999.999.999.990", true)]
    public void DeCadaCien_SeCortaHaciaElCero(int ventas, long ganancia, int pesos, string texto, bool perdio)
    {
        var deCadaCien = Graficas.DeCadaCien(Money.De(ventas), Money.De(ganancia)).ShouldNotBeNull();

        deCadaCien.ShouldBe(new DeCadaCien(pesos, $"De cada $ 100 que vendió, {texto}", perdio));
        (deCadaCien.Frase + deCadaCien.Cantidad).ShouldBe(deCadaCien.Texto);
        deCadaCien.Cantidad.ShouldStartWith("$ ");
        deCadaCien.Cantidad.ShouldNotContain("vendió");
    }

    [Fact]
    public void DeCadaCien_SinVentas_EsNulo() => Graficas.DeCadaCien(Money.Cero, Money.De(-300_000m)).ShouldBeNull();

    [Fact]
    public void PorMonto_MideFrenteAlMayorYEscribePesosEnteros() =>
        Graficas.PorMonto([new("Jeans", 1_640_000.50m), new("Gorras", 820_000.25m), new("Muestras", 0m)]).ShouldBe(
        [
            new BarraHorizontal("Jeans", "$ 1.640.001", null, 1),
            new BarraHorizontal("Gorras", "$ 820.000", null, 0.5),
            new BarraHorizontal("Muestras", "$ 0", null, 0),
        ]);

    [Fact]
    public void PorMonto_ConTodoEnCero_NoDivideEntreCero() =>
        Graficas.PorMonto([new("Muestras", 0m)]).Single().Parte.ShouldBe(0);

    [Theory]
    [InlineData(new[] { 3_500_000, 1_360_000 }, new[] { "72 %", "28 %" })]
    [InlineData(new[] { 100, 100, 100 }, new[] { "34 %", "33 %", "33 %" })]
    [InlineData(new[] { 335, 335, 330 }, new[] { "33 %", "34 %", "33 %" })]
    [InlineData(new[] { 505, 495 }, new[] { "50 %", "50 %" })]
    [InlineData(new[] { 1_000 }, new[] { "100 %" })]
    public void PorCanal_LosPorcentajesSumanCien_YElMayorRecibeLaDiferencia(int[] montos, string[] esperados)
    {
        var canales = Graficas.PorCanal([.. montos.Select((m, i) => new VentasPorCanal($"Canal {i}", false, m))]);

        canales.Select(c => c.Nota).ShouldBe(esperados);
        canales[0].Lectura.ShouldBe($"Canal 0: {canales[0].Valor}, {esperados[0]}");
    }

    [Fact]
    public void PorCanal_SinMontos_NoPonePorcentajes() =>
        Graficas.PorCanal([new("Tienda", false, 0m)]).ShouldBe([new BarraHorizontal("Tienda", "$ 0", null, 0)]);

    [Fact]
    public void Comparar_MideSinSignoYMarcaLasPerdidas() =>
        Graficas.Comparar("Diciembre", -50_000m, "Noviembre completo", 100_000m).ShouldBe(
        [
            new BarraComparada("Diciembre", "−$ 50.000", 0.5, Perdio: true, EsAnterior: false),
            new BarraComparada("Noviembre completo", "$ 100.000", 1, Perdio: false, EsAnterior: true),
        ]);

    [Fact]
    public void Comparar_LosDosEnCero_NoDivideEntreCero() =>
        Graficas.Comparar("Diciembre", 0m, "Noviembre", 0m).Select(b => b.Parte).ShouldBe([0, 0]);

    [Fact]
    public void VentasEnElTiempo_UnMesVaDiaPorDiaConCeros()
    {
        var barras = Graficas.VentasEnElTiempo(
            [new VentasDelDia(new DateOnly(2026, 12, 3), 100m), new VentasDelDia(new DateOnly(2026, 12, 4), 50m)],
            new DateOnly(2026, 12, 1),
            new DateOnly(2026, 12, 31),
            Hoy);

        barras.Count.ShouldBe(31);
        barras[2].Parte.ShouldBe(1);
        barras[3].Parte.ShouldBe(0.5);
        barras[0].Etiqueta.ShouldBe("1");
        barras[1].Etiqueta.ShouldBeEmpty();
        barras[4].Etiqueta.ShouldBe("5");
    }

    [Fact]
    public void VentasEnElTiempo_UnRangoLargoSeAgrupaPorMes()
    {
        var barras = Graficas.VentasEnElTiempo(
            [new VentasDelDia(new DateOnly(2026, 1, 3), 100m), new VentasDelDia(new DateOnly(2026, 1, 9), 50.4m), new VentasDelDia(new DateOnly(2026, 3, 1), 30m)],
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 12, 31),
            Hoy);

        barras.Count.ShouldBe(12);
        barras.Take(3).Select(b => b.Valor).ShouldBe(["$ 150", "$ 0", "$ 30"]);
    }

    [Fact]
    public void VentasEnElTiempo_UnRangoDeDosAnosLlevaElAnoEnCadaMes()
    {
        var barras = Graficas.VentasEnElTiempo(
            [new VentasDelDia(new DateOnly(2026, 1, 3), 100m)], new DateOnly(2025, 11, 15), new DateOnly(2026, 2, 10), Hoy);

        barras.Count.ShouldBe(4);
        barras[0].Etiqueta.ShouldStartWith("nov");
        barras[0].Etiqueta.ShouldEndWith("25");
        barras[2].Etiqueta.ShouldEndWith("26");
        barras[2].Valor.ShouldBe("$ 100");
    }

    // Donde no está hoy no hay nada que resaltar: todas van del color del negocio.
    [Theory]
    [InlineData("2026-12-01", "2026-12-31", "Martes 15 de diciembre")]
    [InlineData("2026-01-01", "2026-12-31", "diciembre de 2026")]
    [InlineData("2026-11-01", "2026-11-30", null)]
    public void VentasEnElTiempo_ResaltaHoySiEstaEnElPeriodo(string desde, string hasta, string? resaltada)
    {
        var barras = Graficas.VentasEnElTiempo([], Fecha(desde), Fecha(hasta), Hoy);

        barras.Where(b => !b.Tenue).Select(b => b.Nombre).ShouldBe(resaltada is null ? barras.Select(b => b.Nombre) : [resaltada]);
    }

    private static DateOnly Fecha(string texto) => DateOnly.Parse(texto, CultureInfo.InvariantCulture);

    private static decimal Leer(string monto) =>
        decimal.Parse(monto.Replace("$ ", string.Empty, StringComparison.Ordinal).Replace('−', '-'), CultureInfo.CurrentCulture);

    private static void EstanDentro(IEnumerable<EscalonDeBalance> pasos) =>
        pasos.ShouldAllBe(p => p.Inicio >= 0 && p.Ancho >= 0 && p.Inicio + p.Ancho <= 1 + Tolerancia);

    private static IEnumerable<(double Inicio, double Ancho)> Medidas(IEnumerable<EscalonDeBalance> pasos, double maximo) =>
        pasos.Select(p => (Math.Round(p.Inicio * maximo), Math.Round(p.Ancho * maximo)));

    private static IndicadoresDeBalance Indicadores(
        decimal ventas, decimal comisiones, decimal costo, decimal fijos, decimal variables) => new(
        Money.De(ventas), Money.De(comisiones), Money.De(costo), Money.De(fijos), Money.De(variables),
        Money.Cero, Money.Cero, Money.Cero, 0, Money.Cero, Money.Cero);
}
