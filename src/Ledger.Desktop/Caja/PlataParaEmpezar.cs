using Ledger.Application.Caja;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Caja;

// Lo que se propone y se dice al abrir la caja, igual en su pantalla y al cobrar la primera venta del día.
public static class PlataParaEmpezar
{
    public const string NoEntendida =
        "Escriba con cuánta plata empieza, por ejemplo 100.000. Si el cajón está vacío, escriba 0.";

    // La base de la última caja; vacío si no hay ninguna.
    public static string Proponer(EstadoDeCaja estado)
    {
        ArgumentNullException.ThrowIfNull(estado);
        return estado.BaseSugerida is decimal valor ? FormatoMoneda.ParaEditar(valor) : string.Empty;
    }

    // La plata que ya entró o salió hoy, sin caja; vacío si no hubo.
    public static string ContarElEfectivoPrevio(EstadoDeCaja estado)
    {
        ArgumentNullException.ThrowIfNull(estado);
        return FormatoMoneda.SinPartir(FormatoMoneda.EnPesos(estado.EfectivoDeHoy) switch
        {
            > 0m and var entro => $"Hoy ya entraron {FormatoMoneda.Formatear(entro)} en efectivo. "
                + "Al abrir la caja quedan incluidos: no los cuente aquí.",
            < 0m and var salio => $"Hoy ya salieron {FormatoMoneda.Formatear(-salio)} en efectivo. "
                + "Al abrir la caja quedan incluidos: súmelos a lo que cuente.",
            _ => string.Empty,
        });
    }
}
