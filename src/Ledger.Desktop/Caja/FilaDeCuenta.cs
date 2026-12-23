using Ledger.Application.Caja;
using Ledger.Desktop.Common;
using Ledger.Domain.Caja;

namespace Ledger.Desktop.Caja;

// Un renglón de "Debe haber en el cajón" o de "No está en el cajón".
public sealed record FilaDeCuenta(string Rubro, string Valor, string Detalle = "")
{
    public static IReadOnlyList<FilaDeCuenta> De(CuentaDeCaja cuenta, IEnumerable<HechoDeCaja> hechos)
    {
        // La que se cobró y se anuló hoy no cuenta.
        int ventas = hechos.Where(h => h.Rubro == RubroDeCaja.Ventas).Sum(h => h.EsAnulacion ? -1 : 1);
        return
        [
            .. CuentaEnTexto.Renglones(cuenta).Select(r => new FilaDeCuenta(
                r.Nombre, r.Valor, r.Rubro == RubroDeCaja.Ventas && ventas > 0 ? $"{ventas} en efectivo" : r.Detalle)),
        ];
    }

    public static FilaDeCuenta De(OtroPago pago)
    {
        ArgumentNullException.ThrowIfNull(pago);
        return new(pago.Metodo, FormatoMoneda.FormatearPromedio(pago.Valor));
    }
}
