using System.Globalization;

namespace Ledger.Desktop.Common;

public static class FechasEnTexto
{
    // Lo que se dice cuando en el campo de una fecha se escribe algo que no lo es.
    public const string NoEntendida = "La fecha no se entendió. Escríbala como 15/01/2027 o elíjala en el calendario.";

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

    // "Sábado 19 de diciembre", también si es hoy.
    public static string DiaCompleto(DateOnly dia, DateOnly hoy) =>
        ConMayuscula(ConMes(dia, hoy));

    // "lunes 21", para ponerlo en medio de una frase. Pasadas cuatro semanas ese número se repite: va con su mes.
    public static string DiaEnFrase(DateOnly dia, DateOnly hoy) =>
        hoy.DayNumber - dia.DayNumber < CuatroSemanas
            ? dia.ToString("dddd d", Colombia)
            : ConMes(dia, hoy);

    // "Diciembre" o "Diciembre de 2025".
    public static string Mes(DateOnly dia, DateOnly hoy) =>
        ConMayuscula(dia.ToString(dia.Year == hoy.Year ? "MMMM" : "MMMM 'de' yyyy", Colombia));

    // "diciembre", para ponerlo en medio de una frase.
    public static string NombreDelMes(DateOnly dia) => dia.ToString("MMMM", Colombia);

    // "lunes", para ponerlo en medio de una frase.
    public static string NombreDelDia(DateOnly dia) => dia.ToString("dddd", Colombia);

    // "lun", para poner bajo el número del día.
    public static string DiaDeLaSemana(DateOnly dia) => Colombia.DateTimeFormat.GetAbbreviatedDayName(dia.DayOfWeek).TrimEnd('.');

    public static string Momento(DateTime fecha, DateOnly hoy)
    {
        var dia = DateOnly.FromDateTime(fecha);
        return $"{DiaBreve(dia, hoy)}, {Hora(fecha)}";
    }

    public static string DiaBreve(DateOnly dia, DateOnly hoy) => Cercano(dia, hoy) ?? DiaCorto(dia, hoy);

    public static string Hora(DateTime fecha) => $"{fecha.ToString("h:mm", Colombia)} {fecha.ToString("tt", Colombia)}";

    // La abreviatura con punto ("dic."): la que .NET pone junto al número del día va sin él.
    public static string DiaCorto(DateOnly dia, DateOnly hoy)
    {
        string corto = $"{dia.Day} {Colombia.DateTimeFormat.GetAbbreviatedMonthName(dia.Month)}";
        return dia.Year == hoy.Year ? corto : $"{corto} {dia.Year}";
    }

    public static string ConMayuscula(string texto)
    {
        ArgumentException.ThrowIfNullOrEmpty(texto);
        return char.ToUpper(texto[0], Colombia) + texto[1..];
    }

    private static string ConMes(DateOnly dia, DateOnly hoy) =>
        dia.ToString(dia.Year == hoy.Year ? "dddd d 'de' MMMM" : "dddd d 'de' MMMM 'de' yyyy", Colombia);

    private static string? Cercano(DateOnly dia, DateOnly hoy) =>
        dia == hoy ? "Hoy" : dia == hoy.AddDays(-1) ? "Ayer" : null;
}
