using Ledger.Application.Caja;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Caja;

// Lo que se ve al elegir un día. Contado y Nota: vacíos si no los hay. Explicacion: por qué no hay cuenta, si no la hay.
// Cierre: lo que se guarda en PDF; nulo si ese día no se cerró la caja.
public sealed record CuentaDelDia(string Fecha, string Horario, EstadoDelDia Estado)
{
    public IReadOnlyList<FilaDeCuenta> Renglones { get; private init; } = [];

    public string Debia { get; private init; } = string.Empty;

    public string Contado { get; private init; } = string.Empty;

    public string Nota { get; private init; } = string.Empty;

    public string LoQueCambio { get; private init; } = string.Empty;

    public string Explicacion { get; private init; } = string.Empty;

    public DiaDeCaja? Cierre { get; private init; }

    public bool EstaCerrada => Cierre is not null;

    public bool TieneCuenta => Renglones.Count > 0;

    public static CuentaDelDia De(DiaDeCaja dia, DateOnly hoy)
    {
        ArgumentNullException.ThrowIfNull(dia);
        return new(FechasEnTexto.DiaCompleto(dia.Dia, hoy), ContarElHorario(dia, hoy), EstadoDelDia.De(dia))
        {
            Renglones = FilaDeCuenta.De(dia.Cuenta, []),
            Debia = FormatoMoneda.FormatearPromedio(dia.Cuenta.Esperado.Valor),
            Contado = dia.Contado is decimal contado ? FormatoMoneda.FormatearPromedio(contado) : string.Empty,
            Nota = dia.Nota ?? string.Empty,
            LoQueCambio = CuentaEnTexto.LoQueCambio(dia),
            Cierre = dia.Contado is null ? null : dia,
        };
    }

    public static CuentaDelDia De(DiaSinCaja dia, DateOnly hoy)
    {
        ArgumentNullException.ThrowIfNull(dia);
        string cobros = dia.Cobros == 1 ? "1 pago" : $"{dia.Cobros:N0} pagos";
        return new(FechasEnTexto.DiaCompleto(dia.Dia, hoy), "No se abrió la caja", EstadoDelDia.SinCaja)
        {
            Explicacion = FormatoMoneda.SinPartir(
                $"Hubo {cobros} en efectivo por {FormatoMoneda.FormatearPromedio(dia.Efectivo)}. "
                + "Como no se abrió la caja, no hay cuenta para comparar."),
        };
    }

    // Una caja puede cerrarse un día después, y las dos horas solas parecerían del mismo.
    private static string ContarElHorario(DiaDeCaja dia, DateOnly hoy)
    {
        string abierta = FechasEnTexto.Hora(dia.Abierta);
        if (dia.Cerrada is not DateTime cerrada)
        {
            return $"Abierta a las {abierta}";
        }

        var diaDelCierre = DateOnly.FromDateTime(cerrada);
        return diaDelCierre == dia.Dia
            ? $"{abierta} a {FechasEnTexto.Hora(cerrada)}"
            : $"De {abierta} al {FechasEnTexto.DiaEnFrase(diaDelCierre, hoy)} a las {FechasEnTexto.Hora(cerrada)}";
    }
}
