using Ivranoq.Application.Caja;
using Ivranoq.Application.Common;
using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Caja;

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
                .Select(d => new UltimoDia(PrimeraLetra.EnMayuscula(FechasEnTexto.DiaEnFrase(d.Dia, hoy)), d.Estado)),
        ];
    }
}
