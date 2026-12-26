using System.Globalization;

namespace Treoven.Application.Respaldos;

// Se guardan por niveles para poder volver a cualquier mes del último año (RF-RES-01). Los manuales nunca se borran solos.
public static class ConservacionDeRespaldos
{
    public const int Diarios = 7;
    public const int Semanales = 4;
    public const int Mensuales = 12;
    public const int CopiasDeSeguridad = 3;

    public static IReadOnlyList<RespaldoResumen> Sobrantes(IEnumerable<RespaldoResumen> respaldos)
    {
        ArgumentNullException.ThrowIfNull(respaldos);
        var recientesPrimero = respaldos.OrderByDescending(r => r.Fecha).ToList();
        var automaticos = recientesPrimero.Where(r => r.Tipo == TipoDeRespaldo.Automatico).ToList();

        var conservados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        conservados.UnionWith(ElMasRecienteDeCada(automaticos, r => DateOnly.FromDateTime(r.Fecha), Diarios));
        conservados.UnionWith(ElMasRecienteDeCada(
            automaticos, r => (ISOWeek.GetYear(r.Fecha), ISOWeek.GetWeekOfYear(r.Fecha)), Semanales));
        conservados.UnionWith(ElMasRecienteDeCada(automaticos, r => (r.Fecha.Year, r.Fecha.Month), Mensuales));

        var copiasSobrantes = recientesPrimero
            .Where(r => r.Tipo is TipoDeRespaldo.AntesDeRestaurar or TipoDeRespaldo.AntesDeActualizar)
            .GroupBy(r => r.Tipo)
            .SelectMany(g => g.Skip(CopiasDeSeguridad));

        return [.. automaticos.Where(r => !conservados.Contains(r.Ruta)).Concat(copiasSobrantes)];
    }

    private static IEnumerable<string> ElMasRecienteDeCada<TClave>(
        IEnumerable<RespaldoResumen> recientesPrimero, Func<RespaldoResumen, TClave> periodo, int cuantos) =>
        recientesPrimero.GroupBy(periodo).Take(cuantos).Select(g => g.First().Ruta);
}
