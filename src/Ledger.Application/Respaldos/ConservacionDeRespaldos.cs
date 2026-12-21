using System.Globalization;

namespace Ledger.Application.Respaldos;

// RF-RES-01 (ADR-0015): los automáticos se conservan por niveles, diario, semanal y mensual, para poder volver a
// cualquier mes del último año y no solo a los últimos días. Las copias de antes de restaurar o de actualizar solo
// sirven para deshacer algo reciente. Los manuales nunca se borran solos: los hizo la dueña a propósito.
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

    // La lista viene de la más reciente a la más vieja, así que el primero de cada grupo es el más reciente.
    private static IEnumerable<string> ElMasRecienteDeCada<TClave>(
        IEnumerable<RespaldoResumen> recientesPrimero, Func<RespaldoResumen, TClave> periodo, int cuantos) =>
        recientesPrimero.GroupBy(periodo).Take(cuantos).Select(g => g.First().Ruta);
}
