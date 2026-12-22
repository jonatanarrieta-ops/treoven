using System.Globalization;

namespace Ledger.Domain.Common;

// Pesos redondeados a centavos. En la base se guarda como entero en centavos (ver MoneyConverter).
public readonly record struct Money : IComparable<Money>
{
    private const int Decimales = 2;
    private const decimal CentavosPorPeso = 100m;

    private Money(decimal valor) => Valor = valor;

    public static Money Cero => default;

    // El mayor monto que se registra, muy por encima de cualquiera real: deja sumar muchos sin pasar lo que cabe en la base.
    public static Money MaximoRegistrable => new(999_999_999_999m);

    public decimal Valor { get; }

    public long Centavos => decimal.ToInt64(Valor * CentavosPorPeso);

    public static Money De(decimal pesos) => new(Redondear(pesos));

    public static Money DesdeCentavos(long centavos) => new(centavos / CentavosPorPeso);

    private static decimal Redondear(decimal valor) => Math.Round(valor, Decimales, MidpointRounding.AwayFromZero);

    // En pesos enteros, para mostrar.
    public Money EnPesos() => new(Math.Round(Valor, MidpointRounding.AwayFromZero));

    public static Money operator +(Money izquierda, Money derecha) => new(izquierda.Valor + derecha.Valor);

    public static Money operator -(Money izquierda, Money derecha) => new(izquierda.Valor - derecha.Valor);

    public static Money operator -(Money valor) => new(-valor.Valor);

    public static Money operator *(Money precio, int cantidad) => new(precio.Valor * cantidad);

    public static bool operator <(Money izquierda, Money derecha) => izquierda.Valor < derecha.Valor;

    public static bool operator >(Money izquierda, Money derecha) => izquierda.Valor > derecha.Valor;

    public static bool operator <=(Money izquierda, Money derecha) => izquierda.Valor <= derecha.Valor;

    public static bool operator >=(Money izquierda, Money derecha) => izquierda.Valor >= derecha.Valor;

    public int CompareTo(Money other) => Valor.CompareTo(other.Valor);

    public override string ToString() => Valor.ToString("0.00", CultureInfo.InvariantCulture);
}
