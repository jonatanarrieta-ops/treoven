using Ledger.Application.Caja;
using Ledger.Desktop.Common;
using Ledger.Domain.Caja;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Caja;

// Un renglón de "Debe haber en el cajón" o de "No está en el cajón".
public sealed record FilaDeCuenta(string Rubro, string Valor, string Detalle = "")
{
    public static IReadOnlyList<FilaDeCuenta> De(CuentaDeCaja cuenta, IEnumerable<HechoDeCaja> hechos)
    {
        ArgumentNullException.ThrowIfNull(cuenta);

        // La que se cobró y se anuló hoy no cuenta.
        int ventas = hechos.Where(h => h.Rubro == RubroDeCaja.Ventas).Sum(h => h.EsAnulacion ? -1 : 1);
        (string Rubro, Money Valor, string Detalle)[] rubros =
        [
            ("Ventas", cuenta.Ventas, ventas > 0 ? $"{ventas} en efectivo" : string.Empty),
            ("Abonos", cuenta.Abonos, string.Empty),
            ("Gastos", cuenta.Gastos, string.Empty),
            ("Metió", cuenta.Entradas, string.Empty),
            ("Sacó", cuenta.Retiros, string.Empty),
            ("Devoluciones", cuenta.Devoluciones, "de otros días"),
        ];
        return
        [
            new("Empezó con", FormatoMoneda.FormatearPromedio(cuenta.Base.Valor)),
            .. rubros
                .Where(r => r.Valor.EnPesos() != Money.Cero)
                .Select(r => new FilaDeCuenta(r.Rubro, ConSigno(FormatoMoneda.EnPesos(r.Valor.Valor)), r.Detalle)),
        ];
    }

    public static FilaDeCuenta De(OtroPago pago)
    {
        ArgumentNullException.ThrowIfNull(pago);
        return new(pago.Metodo, FormatoMoneda.FormatearPromedio(pago.Valor));
    }

    public static string ConSigno(decimal valor) => (valor > 0m ? "+" : string.Empty) + FormatoMoneda.Formatear(valor);
}
