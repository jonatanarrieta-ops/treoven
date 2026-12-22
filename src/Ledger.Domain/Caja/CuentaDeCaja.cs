using Ledger.Domain.Common;

namespace Ledger.Domain.Caja;

// Lo que debe haber en el cajón, por rubro. Cada rubro conserva el signo de sus hechos.
public sealed record CuentaDeCaja(
    Money Base, Money Ventas, Money Abonos, Money Gastos, Money Entradas, Money Retiros, Money Devoluciones)
{
    public Money Esperado => Base + Ventas + Abonos + Gastos + Entradas + Retiros + Devoluciones;

    // Negativa si falta plata; positiva si sobra. En el cajón no hay centavos: se compara en pesos enteros, como se ve en
    // pantalla.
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
