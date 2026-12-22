using Ledger.Application.Caja;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Caja;

// Un renglón de "Últimos días".
public sealed record UltimoDia(string Dia, EstadoDelDia Estado)
{
    private const int CuantosSeVen = 5;

    public static IReadOnlyList<UltimoDia> De(HistorialDeCaja historial, DateOnly hoy, DateOnly? sinCerrar)
    {
        ArgumentNullException.ThrowIfNull(historial);
        return
        [
            .. historial.Dias.Select(d => (d.Dia, Estado: EstadoDelDia.De(d)))
                .Concat(historial.SinCaja.Select(d => (d.Dia, Estado: EstadoDelDia.SinCaja)))
                .Where(d => d.Dia != sinCerrar)
                .OrderByDescending(d => d.Dia)
                .Take(CuantosSeVen)
                .Select(d => new UltimoDia(FechasEnTexto.ConMayuscula(FechasEnTexto.DiaEnFrase(d.Dia, hoy)), d.Estado)),
        ];
    }
}
