using System.Globalization;
using Ledger.Application.Balance;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Balance;

public sealed record BarraHorizontal(string Etiqueta, string Valor, double Ancho);

public sealed record LeyendaDeCanal(string Canal, string Valor, bool EsVirtual);

public sealed record LineaDeDinero(string Metodo, string Monto);

// Convierte los montos del balance en barras ya medidas, para que la vista solo las dibuje.
public static class Graficas
{
    public const double AltoMaximo = 140;
    public const double AnchoMaximo = 190;
    private const double AltoMinimo = 2;
    private const int DiasMaximosPorDia = 62;
    private const int EtiquetasCadaCincoDesde = 16;

    // Un mes se ve día por día (con ceros en los días sin ventas); un rango largo se agrupa por mes.
    public static IReadOnlyList<BarraVertical> VentasEnElTiempo(IReadOnlyList<VentasDelDia> dias, DateOnly desde, DateOnly hasta)
    {
        ArgumentNullException.ThrowIfNull(dias);
        int totalDias = hasta.DayNumber - desde.DayNumber + 1;
        var porDia = dias.ToDictionary(d => d.Dia, d => d.Monto);

        List<(string Etiqueta, string Nombre, decimal Monto)> puntos;
        if (totalDias <= DiasMaximosPorDia)
        {
            puntos = [.. Enumerable.Range(0, totalDias).Select(i =>
            {
                var dia = desde.AddDays(i);
                bool conEtiqueta = totalDias <= EtiquetasCadaCincoDesde || dia.Day == 1 || dia.Day % 5 == 0;
                return (
                    conEtiqueta ? dia.Day.ToString(CultureInfo.CurrentCulture) : string.Empty,
                    FechasEnTexto.DiaCompleto(dia, hasta),
                    porDia.GetValueOrDefault(dia));
            })];
        }
        else
        {
            puntos = PorMes(dias, desde, hasta);
        }

        decimal maximo = puntos.Count == 0 ? 0 : puntos.Max(p => p.Monto);
        return [.. puntos.Select(p => new BarraVertical(p.Etiqueta, p.Nombre, FormatoMoneda.Formatear(p.Monto), Alto(p.Monto, maximo)))];
    }

    // Todos los meses del rango, con cero los que no tuvieron ventas: si no, un mes vacío desaparece del eje.
    private static List<(string Etiqueta, string Nombre, decimal Monto)> PorMes(
        IReadOnlyList<VentasDelDia> dias, DateOnly desde, DateOnly hasta)
    {
        var porMes = dias
            .GroupBy(d => new DateOnly(d.Dia.Year, d.Dia.Month, 1))
            .ToDictionary(g => g.Key, g => g.Sum(d => d.Monto));
        var primero = new DateOnly(desde.Year, desde.Month, 1);
        int totalMeses = ((hasta.Year - desde.Year) * 12) + hasta.Month - desde.Month + 1;
        string formato = desde.Year == hasta.Year ? "MMM" : "MMM yy";
        return [.. Enumerable.Range(0, totalMeses).Select(i =>
        {
            var mes = primero.AddMonths(i);
            return (
                mes.ToString(formato, CultureInfo.CurrentCulture),
                mes.ToString("MMMM 'de' yyyy", CultureInfo.CurrentCulture),
                porMes.GetValueOrDefault(mes));
        })];
    }

    public static IReadOnlyList<BarraHorizontal> PorCategoria(IReadOnlyList<MontoPorEtiqueta> categorias)
    {
        ArgumentNullException.ThrowIfNull(categorias);
        decimal maximo = categorias.Count == 0 ? 0 : categorias.Max(c => c.Monto);
        return [.. categorias.Select(c => new BarraHorizontal(
            c.Etiqueta, FormatoMoneda.Formatear(c.Monto), maximo <= 0 ? 0 : (double)(c.Monto / maximo) * AnchoMaximo))];
    }

    // Actual contra anterior: el alto va por valor absoluto y la barra se marca si es pérdida.
    public static IReadOnlyList<BarraVertical> Comparacion(decimal actual, decimal anterior)
    {
        decimal maximo = Math.Max(Math.Abs(actual), Math.Abs(anterior));
        return
        [
            Comparada("Periodo anterior", anterior, maximo),
            Comparada("Este periodo", actual, maximo),
        ];
    }

    private static BarraVertical Comparada(string nombre, decimal monto, decimal maximo) =>
        new(nombre, nombre, FormatoMoneda.Formatear(monto), Alto(Math.Abs(monto), maximo), Negativa: monto < 0);

    private static double Alto(decimal valor, decimal maximo) =>
        valor <= 0 ? AltoMinimo : BarraVertical.Medir(valor, maximo, AltoMaximo, AltoMinimo);
}
