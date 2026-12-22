using System.Globalization;
using Ledger.Application.Balance;
using Ledger.Desktop.Balance;

namespace Ledger.Desktop.Tests.Balance;

public sealed class TextosDeBalanceTests
{
    private static readonly DateOnly Hoy = new(2026, 12, 15);

    public TextosDeBalanceTests() => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");

    [Theory]
    [InlineData("2026-12-01", "2026-12-31", "1 al 31 de diciembre de 2026")]
    [InlineData("2026-11-28", "2026-12-04", "28 de noviembre al 4 de diciembre de 2026")]
    [InlineData("2025-12-20", "2026-01-10", "20 de diciembre de 2025 al 10 de enero de 2026")]
    [InlineData("2026-12-05", "2026-12-05", "5 de diciembre de 2026")]
    public void Rango_SeEscribeComoSeDice(string desde, string hasta, string esperado) =>
        TextosDeBalance.Rango(Fecha(desde), Fecha(hasta)).ShouldBe(esperado);

    [Theory]
    [InlineData("2026-12-01", "2026-12-31", "Del 1 al 31 de diciembre de 2026")]
    [InlineData("2026-12-05", "2026-12-05", "5 de diciembre de 2026")]
    public void Subtitulo_DiceDelSoloSiHayDosFechas(string desde, string hasta, string esperado) =>
        TextosDeBalance.Subtitulo(Fecha(desde), Fecha(hasta)).ShouldBe(esperado);

    [Theory]
    [InlineData("2026-12-01", "2026-12-31", "Diciembre")]
    [InlineData("2025-11-01", "2025-11-30", "Noviembre de 2025")]
    [InlineData("2026-01-01", "2026-12-31", "2026")]
    [InlineData("2026-12-15", "2026-12-15", "15 dic.")]
    [InlineData("2026-12-09", "2026-12-15", "9 al 15 dic.")]
    [InlineData("2026-11-28", "2026-12-04", "28 nov. al 4 dic.")]
    [InlineData("2025-12-28", "2026-01-04", "28 dic. 2025 al 4 ene.")]
    [InlineData("2025-12-03", "2025-12-04", "3 al 4 dic. 2025")]
    [InlineData("2026-12-01", "2026-12-15", "1 al 15 dic.")]
    public void Nombre_ElMesYElAnioCompletosLlevanElSuyo(string desde, string hasta, string esperado) =>
        TextosDeBalance.Nombre(Fecha(desde), Fecha(hasta), Hoy).ShouldBe(esperado);

    // Lo que va del periodo en curso se compara con uno entero: hay que decirlo.
    [Theory]
    [InlineData("2026-12-01", "2026-12-31", "Noviembre completo")]
    [InlineData("2026-11-01", "2026-11-30", "Octubre")]
    [InlineData("2026-01-01", "2026-12-31", "2025 completo")]
    [InlineData("2025-01-01", "2025-12-31", "2024")]
    [InlineData("2026-12-09", "2026-12-15", "2 al 8 dic.")]
    public async Task NombreDelAnterior_DiceCompletoSiElQueSeVeEstaEnCurso(string desde, string hasta, string esperado) =>
        TextosDeBalance.NombreDelAnterior(await BalanceDe(desde, hasta), Hoy).ShouldBe(esperado);

    // El nombre es del periodo con el que se comparó de verdad, no de uno vuelto a calcular.
    [Fact]
    public async Task NombreDelAnterior_EsElDelPeriodoQueTraeElBalance()
    {
        var balance = await BalanceDe("2026-11-01", "2026-11-30") with
        {
            DesdeAnterior = Fecha("2026-08-01"), HastaAnterior = Fecha("2026-08-31"),
        };

        TextosDeBalance.NombreDelAnterior(balance, Hoy).ShouldBe("Agosto");
    }

    [Theory]
    [InlineData("2026-12-01", "2026-12-31", "Compró este mes")]
    [InlineData("2026-11-01", "2026-11-30", "Compró en noviembre")]
    [InlineData("2025-11-01", "2025-11-30", "Compró en noviembre de 2025")]
    [InlineData("2026-01-01", "2026-12-31", "Compró este año")]
    [InlineData("2025-01-01", "2025-12-31", "Compró en 2025")]
    [InlineData("2026-12-15", "2026-12-15", "Compró hoy")]
    [InlineData("2026-12-05", "2026-12-05", "Compró el 5 dic.")]
    [InlineData("2026-12-09", "2026-12-15", "Compró del 9 al 15 dic.")]
    public void Compro_DiceCuando(string desde, string hasta, string esperado) =>
        TextosDeBalance.Compro(Fecha(desde), Fecha(hasta), Hoy).ShouldBe(esperado);

    [Theory]
    [InlineData("2026-12-31", "Lo que tiene hoy")]
    [InlineData("2026-12-15", "Lo que tiene hoy")]
    [InlineData("2026-11-30", "Lo que tenía al 30 de noviembre")]
    [InlineData("2025-11-30", "Lo que tenía al 30 de noviembre de 2025")]
    public void LoQueTiene_EnUnPeriodoPasado_DiceLaFecha(string hasta, string esperado) =>
        TextosDeBalance.LoQueTiene(Fecha(hasta), Hoy).ShouldBe(esperado);

    private static Task<BalanceDelPeriodo> BalanceDe(string desde, string hasta) =>
        new BalanceFalso().CalcularAsync(Fecha(desde), Fecha(hasta));

    private static DateOnly Fecha(string texto) => DateOnly.Parse(texto, CultureInfo.InvariantCulture);
}
