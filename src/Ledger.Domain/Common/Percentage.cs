using System.Globalization;

namespace Ledger.Domain.Common;

// 10,5 % se maneja y se guarda como 1050 puntos básicos.
public readonly record struct Percentage
{
    private const int PuntosBasicosPorPunto = 100;
    private const int PuntosBasicosMaximos = 100 * PuntosBasicosPorPunto;
    private const int Decimales = 2;

    private Percentage(int puntosBasicos) => PuntosBasicos = puntosBasicos;

    public static Percentage Cero => default;

    public int PuntosBasicos { get; }

    public decimal Valor => (decimal)PuntosBasicos / PuntosBasicosPorPunto;

    public static bool EstaEnRango(decimal porcentaje)
    {
        decimal redondeado = Math.Round(porcentaje, Decimales, MidpointRounding.AwayFromZero);
        return redondeado is >= 0m and <= 100m;
    }

    public static Percentage De(decimal porcentaje)
    {
        decimal redondeado = Math.Round(porcentaje, Decimales, MidpointRounding.AwayFromZero);
        return DesdePuntosBasicos(decimal.ToInt32(redondeado * PuntosBasicosPorPunto));
    }

    public static Percentage DesdePuntosBasicos(int puntosBasicos)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(puntosBasicos);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(puntosBasicos, PuntosBasicosMaximos);
        return new Percentage(puntosBasicos);
    }

    public Money AplicarA(Money monto) => Money.De(monto.Valor * PuntosBasicos / PuntosBasicosMaximos);

    public override string ToString() => Valor.ToString("0.##", CultureInfo.InvariantCulture) + " %";
}
