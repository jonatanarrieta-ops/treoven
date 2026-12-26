using System.Globalization;
using Ivranoq.Application.Common;

namespace Ivranoq.Desktop.Common;

public static class FechasEnTexto
{
    public const string NoSeEntendio = " no se entendió. Escríbala como 15/01/2027";

    public const string NoSeEntendioYEsObligatoria = NoSeEntendio + " o elíjala en el calendario.";

    public const string NoEntendida = "La fecha" + NoSeEntendioYEsObligatoria;

    // Con menos días que estos, "lunes 21" no se confunde con el de otro mes.
    public const int CuatroSemanas = 28;

    private static readonly CultureInfo Colombia = CultureInfo.GetCultureInfo("es-CO");

    public static string Dia(DateOnly dia, DateOnly hoy)
    {
        if (Cercano(dia, hoy) is { } cercano)
        {
            return $"{cercano}, {dia.ToString("dddd d", Colombia)}";
        }

        return DiaCompleto(dia, hoy);
    }

    public static string DiaCompleto(DateOnly dia, DateOnly hoy) =>
        PrimeraLetra.EnMayuscula(ConMes(dia, hoy));

    public static string DiaEnFrase(DateOnly dia, DateOnly hoy) =>
        hoy.DayNumber - dia.DayNumber < CuatroSemanas
            ? dia.ToString("dddd d", Colombia)
            : ConMes(dia, hoy);

    public static string Mes(DateOnly dia, DateOnly hoy) =>
        PrimeraLetra.EnMayuscula(dia.ToString(dia.Year == hoy.Year ? "MMMM" : "MMMM 'de' yyyy", Colombia));

    public static string NombreDelMes(DateOnly dia) => dia.ToString("MMMM", Colombia);

    public static string NombreDelDia(DateOnly dia) => dia.ToString("dddd", Colombia);

    public static string DiaDeLaSemana(DateOnly dia) => Colombia.DateTimeFormat.GetAbbreviatedDayName(dia.DayOfWeek).TrimEnd('.');

    public static string Momento(DateTime fecha, DateOnly hoy)
    {
        var dia = DateOnly.FromDateTime(fecha);
        return $"{DiaBreve(dia, hoy)}, {Hora(fecha)}";
    }

    public static string DiaBreve(DateOnly dia, DateOnly hoy) => Cercano(dia, hoy) ?? DiaCorto(dia, hoy);

    public static string Hora(DateTime fecha) => $"{fecha.ToString("h:mm", Colombia)} {fecha.ToString("tt", Colombia)}";

    // Con punto ("dic."); la abreviatura que .NET pone junto al número del día va sin él.
    public static string DiaCorto(DateOnly dia, DateOnly hoy)
    {
        string corto = $"{dia.Day} {Colombia.DateTimeFormat.GetAbbreviatedMonthName(dia.Month)}";
        return dia.Year == hoy.Year ? corto : $"{corto} {dia.Year}";
    }

    private static string ConMes(DateOnly dia, DateOnly hoy) =>
        dia.ToString(dia.Year == hoy.Year ? "dddd d 'de' MMMM" : "dddd d 'de' MMMM 'de' yyyy", Colombia);

    public static string? Cercano(DateOnly dia, DateOnly hoy) =>
        dia == hoy ? "Hoy" : dia == hoy.AddDays(-1) ? "Ayer" : null;
}
