using Ivranoq.Domain.Common;

namespace Ivranoq.Domain.Caja;

public sealed record CuentaDeCaja(
    Money Base, Money Ventas, Money Abonos, Money Gastos, Money Entradas, Money Retiros, Money Devoluciones)
{
    public Money Esperado => Base + Ventas + Abonos + Gastos + Entradas + Retiros + Devoluciones;

    // Es negativa si falta plata. Se compara en pesos enteros porque en el cajón no hay centavos.
    public Money DiferenciaCon(Money contado) => contado.EnPesos() - Esperado.EnPesos();

    public static CuentaDeCaja De(Money baseInicial, IEnumerable<HechoDeCaja> hechos)
    {
        var porRubro = hechos.ToLookup(h => h.Rubro, h => h.Valor);
        var desconocidos = porRubro.Select(rubro => rubro.Key).Where(rubro => !Enum.IsDefined(rubro)).ToList();
        if (desconocidos.Count > 0)
        {
            throw new ArgumentOutOfRangeException(nameof(hechos), desconocidos[0], "No es un rubro de la caja.");
        }

        return new(
            baseInicial,
            Sumar(RubroDeCaja.Ventas),
            Sumar(RubroDeCaja.Abonos),
            Sumar(RubroDeCaja.Gastos),
            Sumar(RubroDeCaja.Entradas),
            Sumar(RubroDeCaja.Retiros),
            Sumar(RubroDeCaja.Devoluciones));

        Money Sumar(RubroDeCaja rubro) => porRubro[rubro].Aggregate(Money.Cero, (total, valor) => total + valor);
    }
}
