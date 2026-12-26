using Ivranoq.Application.Caja;
using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Caja;

public static class PlataParaEmpezar
{
    public const string NoEntendida =
        "Escriba con cuánta plata empieza, por ejemplo 100.000. Si el cajón está vacío, escriba 0.";

    public static string Proponer(EstadoDeCaja estado)
    {
        ArgumentNullException.ThrowIfNull(estado);
        return estado.BaseSugerida is decimal valor ? FormatoMoneda.ParaEditar(valor) : string.Empty;
    }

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
