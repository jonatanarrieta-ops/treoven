namespace Treoven.Desktop.Common;

public enum Periodo
{
    Hoy,
    UltimosSieteDias,
    EsteMes,
    MesAnterior,
    UltimosTresMeses,
    EsteAnio,
    Todo,
    Rango,
}

public sealed record OpcionDePeriodo(Periodo Periodo, string Nombre);

public static class Periodos
{
    public static IReadOnlyList<OpcionDePeriodo> Opciones { get; } =
    [
        new(Periodo.Hoy, "Hoy"),
        new(Periodo.UltimosSieteDias, "Últimos 7 días"),
        new(Periodo.EsteMes, "Este mes"),
        new(Periodo.MesAnterior, "Mes anterior"),
        new(Periodo.UltimosTresMeses, "Últimos 3 meses"),
        new(Periodo.EsteAnio, "Este año"),
        new(Periodo.Todo, "Todas las fechas"),
        new(Periodo.Rango, "Elegir fechas..."),
    ];

    // "Este mes", "Últimos 3 meses" y "Este año" llegan hasta el final para que se vea lo registrado con fecha futura.
    public static (DateOnly? Desde, DateOnly? Hasta) Resolver(Periodo periodo, DateOnly hoy, DateOnly? desde, DateOnly? hasta)
    {
        var inicioDeMes = new DateOnly(hoy.Year, hoy.Month, 1);
        var finDeMes = inicioDeMes.AddMonths(1).AddDays(-1);
        return periodo switch
        {
            Periodo.Hoy => (hoy, hoy),
            Periodo.UltimosSieteDias => (hoy.AddDays(-6), hoy),
            Periodo.EsteMes => (inicioDeMes, finDeMes),
            Periodo.MesAnterior => (inicioDeMes.AddMonths(-1), inicioDeMes.AddDays(-1)),
            Periodo.UltimosTresMeses => (hoy.AddMonths(-3), finDeMes),
            Periodo.EsteAnio => (new DateOnly(hoy.Year, 1, 1), new DateOnly(hoy.Year, 12, 31)),
            Periodo.Rango => (desde, hasta),
            _ => (null, null),
        };
    }
}
