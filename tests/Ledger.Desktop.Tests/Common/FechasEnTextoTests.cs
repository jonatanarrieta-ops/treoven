using Ledger.Desktop.Common;

namespace Ledger.Desktop.Tests.Common;

public class FechasEnTextoTests
{
    private static readonly DateOnly Hoy = new(2026, 12, 19);

    [Theory]
    [InlineData(2026, 12, 19, "Hoy, sábado 19")]
    [InlineData(2026, 12, 18, "Ayer, viernes 18")]
    [InlineData(2026, 12, 17, "Jueves 17 de diciembre")]
    [InlineData(2025, 12, 17, "Miércoles 17 de diciembre de 2025")]
    public void Dia_DiceHoyAyerOLaFecha(int anio, int mes, int dia, string esperado) =>
        FechasEnTexto.Dia(new DateOnly(anio, mes, dia), Hoy).ShouldBe(esperado);

    // El "p. m." de Colombia va con espacio de no separación: no se parte en dos líneas.
    [Theory]
    [InlineData(2026, 12, 19, 15, 10, "Hoy, 3:10 p.\u00a0m.")]
    [InlineData(2026, 12, 18, 18, 5, "Ayer, 6:05 p.\u00a0m.")]
    [InlineData(2026, 12, 17, 9, 0, "17 dic., 9:00 a.\u00a0m.")]
    [InlineData(2025, 12, 17, 9, 0, "17 dic. 2025, 9:00 a.\u00a0m.")]
    public void Momento_DiceElDiaYLaHora(int anio, int mes, int dia, int hora, int minuto, string esperado) =>
        FechasEnTexto.Momento(new DateTime(anio, mes, dia, hora, minuto, 0), Hoy).ShouldBe(esperado);

    [Theory]
    [InlineData(2026, 1, 2, "2 ene.")]
    [InlineData(2027, 1, 2, "2 ene. 2027")]
    public void DiaCorto_PoneElAnioSoloSiEsOtro(int anio, int mes, int dia, string esperado) =>
        FechasEnTexto.DiaCorto(new DateOnly(anio, mes, dia), Hoy).ShouldBe(esperado);

    [Theory]
    [InlineData(2026, 11, "Noviembre")]
    [InlineData(2025, 11, "Noviembre de 2025")]
    public void Mes_PoneElAnioSoloSiEsOtro(int anio, int mes, string esperado) =>
        FechasEnTexto.Mes(new DateOnly(anio, mes, 5), Hoy).ShouldBe(esperado);

    // Pasadas cuatro semanas, "sábado 21" podría ser de cualquier mes.
    [Theory]
    [InlineData(2026, 12, 18, "viernes 18")]
    [InlineData(2026, 11, 22, "domingo 22")]
    [InlineData(2026, 11, 21, "sábado 21 de noviembre")]
    [InlineData(2025, 12, 17, "miércoles 17 de diciembre de 2025")]
    public void DiaEnFrase_DiceElMesSoloSiHaceFalta(int anio, int mes, int dia, string esperado) =>
        FechasEnTexto.DiaEnFrase(new DateOnly(anio, mes, dia), Hoy).ShouldBe(esperado);
}
