using System.Globalization;
using Ledger.Application.Balance;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Balance;

public static class TextosDeBalance
{
    public static string Rango(DateOnly desde, DateOnly hasta)
    {
        var cultura = CultureInfo.CurrentCulture;
        if (desde == hasta)
        {
            return hasta.ToString("d 'de' MMMM 'de' yyyy", cultura);
        }

        string inicio = desde.Year != hasta.Year
            ? desde.ToString("d 'de' MMMM 'de' yyyy", cultura)
            : desde.Month != hasta.Month ? desde.ToString("d 'de' MMMM", cultura) : desde.Day.ToString(cultura);
        return $"{inicio} al {hasta.ToString("d 'de' MMMM 'de' yyyy", cultura)}";
    }

    public static string Subtitulo(DateOnly desde, DateOnly hasta) =>
        desde == hasta ? Rango(desde, hasta) : $"Del {Rango(desde, hasta)}";

    public static string Nombre(DateOnly desde, DateOnly hasta, DateOnly hoy)
    {
        if (EsUnMes(desde, hasta))
        {
            return FechasEnTexto.Mes(desde, hoy);
        }

        return EsUnAnio(desde, hasta) ? Anio(desde) : RangoCorto(desde, hasta, hoy);
    }

    // Dice "completo" cuando se compara un periodo en curso con uno entero.
    public static string NombreDelAnterior(BalanceDelPeriodo balance, DateOnly hoy)
    {
        ArgumentNullException.ThrowIfNull(balance);
        var (desde, hasta) = (balance.Desde, balance.Hasta);
        string nombre = Nombre(balance.DesdeAnterior, balance.HastaAnterior, hoy);
        bool vaEnCurso = desde <= hoy && hoy <= hasta;
        return vaEnCurso && (EsUnMes(desde, hasta) || EsUnAnio(desde, hasta)) ? $"{nombre} completo" : nombre;
    }

    public static string Compro(DateOnly desde, DateOnly hasta, DateOnly hoy)
    {
        bool vaEnCurso = desde <= hoy && hoy <= hasta;
        if (EsUnMes(desde, hasta))
        {
            return vaEnCurso ? "Compró este mes" : $"Compró en {EnMinuscula(FechasEnTexto.Mes(desde, hoy))}";
        }

        if (EsUnAnio(desde, hasta))
        {
            return vaEnCurso ? "Compró este año" : $"Compró en {Anio(desde)}";
        }

        string rango = RangoCorto(desde, hasta, hoy);
        return desde != hasta ? $"Compró del {rango}" : vaEnCurso ? "Compró hoy" : $"Compró el {rango}";
    }

    public static string LoQueTiene(DateOnly hasta, DateOnly hoy) => hasta >= hoy
        ? "Lo que tiene hoy"
        : $"Lo que tenía al {hasta.Day} de {EnMinuscula(FechasEnTexto.Mes(hasta, hoy))}";

    public static string EnMinuscula(string texto) => char.ToLower(texto[0], CultureInfo.CurrentCulture) + texto[1..];

    private static bool EsUnMes(DateOnly desde, DateOnly hasta) => desde.Day == 1 && hasta == desde.AddMonths(1).AddDays(-1);

    private static bool EsUnAnio(DateOnly desde, DateOnly hasta) =>
        desde.DayOfYear == 1 && hasta == desde.AddYears(1).AddDays(-1);

    private static string Anio(DateOnly dia) => dia.Year.ToString(CultureInfo.CurrentCulture);

    private static string RangoCorto(DateOnly desde, DateOnly hasta, DateOnly hoy)
    {
        string fin = FechasEnTexto.DiaCorto(hasta, hoy);
        if (desde == hasta)
        {
            return fin;
        }

        bool mismoMes = (desde.Year, desde.Month) == (hasta.Year, hasta.Month);
        string inicio = mismoMes
            ? desde.Day.ToString(CultureInfo.CurrentCulture)
            : FechasEnTexto.DiaCorto(desde, desde.Year == hasta.Year ? desde : hoy);
        return $"{inicio} al {fin}";
    }
}
