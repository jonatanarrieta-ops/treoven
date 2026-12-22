using System.Globalization;
using Ledger.Application.Balance;
using Ledger.Desktop.Common;
using Ledger.Domain.Balance;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Balance;

public enum ClaseDeEscalon
{
    Suma,
    Resta,
    Subtotal,
    Resultado,
}

// Un paso de lo que vendió a lo que ganó. Inicio y Ancho: de 0 a 1 sobre todo el dibujo. Negativo: hasta ahí va perdiendo.
public sealed record EscalonDeBalance(string Nombre, string Monto, double Inicio, double Ancho, ClaseDeEscalon Clase, bool Negativo)
{
    public string Lectura => $"{Nombre}: {Monto}";
}

// "De cada $ 100 que vendió, ganó $ 17". Pesos: cuántos puntos de los cien se pintan.
public sealed record DeCadaCien(int Pesos, string Texto, bool Perdio)
{
    // La cantidad del final va resaltada.
    public string Frase => Texto[..InicioDeLaCantidad];

    public string Cantidad => Texto[InicioDeLaCantidad..];

    public string Lectura => $"{Pesos} de 100 puntos";

    private int InicioDeLaCantidad => Texto.LastIndexOf('$');
}

// Parte: de 0 a 1, frente a la más larga. Nota: lo que va en gris junto a la etiqueta, como "72 %".
public sealed record BarraHorizontal(string Etiqueta, string Valor, string? Nota, double Parte)
{
    public string Lectura => Nota is null ? $"{Etiqueta}: {Valor}" : $"{Etiqueta}: {Valor}, {Nota}";
}

// Lo que quedó en un periodo junto al otro. El largo va por valor absoluto: una pérdida se dice con su signo.
public sealed record BarraComparada(string Nombre, string Monto, double Parte, bool Perdio, bool EsAnterior)
{
    public string Lectura => $"{Nombre}: {Monto}";
}

// Convierte los montos del balance en barras ya medidas, para que la vista solo las dibuje.
public static class Graficas
{
    private const double AltoMinimo = 2;
    private const int DiasMaximosPorDia = 62;
    private const int EtiquetasCadaCincoDesde = 16;

    public static bool VaPorMes(DateOnly desde, DateOnly hasta) => hasta.DayNumber - desde.DayNumber + 1 > DiasMaximosPorDia;

    // Un mes se ve día por día (con ceros en los días sin ventas); un rango largo se agrupa por mes. Donde está hoy, se
    // resalta sobre las demás.
    public static IReadOnlyList<BarraVertical> VentasEnElTiempo(
        IReadOnlyList<VentasDelDia> dias, DateOnly desde, DateOnly hasta, DateOnly hoy)
    {
        ArgumentNullException.ThrowIfNull(dias);
        var puntos = VaPorMes(desde, hasta) ? PorMes(dias, desde, hasta, hoy) : PorDia(dias, desde, hasta, hoy);
        decimal maximo = puntos.Max(p => p.Monto);
        bool resalta = puntos.Exists(p => p.EsActual);
        return [.. puntos.Select(p => new BarraVertical(
            p.Etiqueta,
            p.Nombre,
            FormatoMoneda.FormatearPromedio(p.Monto),
            Parte(p.Monto, maximo),
            AltoMinimo,
            Tenue: resalta && !p.EsActual))];
    }

    private static List<(string Etiqueta, string Nombre, decimal Monto, bool EsActual)> PorDia(
        IReadOnlyList<VentasDelDia> dias, DateOnly desde, DateOnly hasta, DateOnly hoy)
    {
        int total = hasta.DayNumber - desde.DayNumber + 1;
        var porDia = dias.ToDictionary(d => d.Dia, d => d.Monto);
        return [.. Enumerable.Range(0, total).Select(i =>
        {
            var dia = desde.AddDays(i);
            bool conEtiqueta = total <= EtiquetasCadaCincoDesde || dia.Day == 1 || dia.Day % 5 == 0;
            return (
                conEtiqueta ? dia.Day.ToString(CultureInfo.CurrentCulture) : string.Empty,
                FechasEnTexto.DiaCompleto(dia, hasta),
                porDia.GetValueOrDefault(dia),
                dia == hoy);
        })];
    }

    // Todos los meses del rango, con cero los que no tuvieron ventas: si no, un mes vacío desaparece del eje.
    private static List<(string Etiqueta, string Nombre, decimal Monto, bool EsActual)> PorMes(
        IReadOnlyList<VentasDelDia> dias, DateOnly desde, DateOnly hasta, DateOnly hoy)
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
                porMes.GetValueOrDefault(mes),
                (mes.Year, mes.Month) == (hoy.Year, hoy.Month));
        })];
    }

    // De lo que vendió a lo que ganó. Todo se mide entre el menor y el mayor valor por el que pasa, con el cero incluido:
    // una pérdida queda a la izquierda del cero y no se sale del dibujo.
    public static IReadOnlyList<EscalonDeBalance> Cascada(IndicadoresDeBalance indicadores)
    {
        ArgumentNullException.ThrowIfNull(indicadores);
        decimal ventas = indicadores.VentasBrutas.Valor;
        decimal netas = indicadores.VentasNetas.Valor;
        decimal bruta = indicadores.UtilidadBruta.Valor;
        decimal sinFijos = bruta - indicadores.GastosFijos.Valor;
        decimal neta = indicadores.UtilidadNeta.Valor;
        (string Nombre, decimal Antes, decimal Despues, ClaseDeEscalon Clase)[] pasos =
        [
            ("Ventas", 0, ventas, ClaseDeEscalon.Suma),
            ("Comisiones", ventas, netas, ClaseDeEscalon.Resta),
            ("Costo de lo vendido", netas, bruta, ClaseDeEscalon.Resta),
            ("Ganancia sin gastos", 0, bruta, ClaseDeEscalon.Subtotal),
            ("Gastos fijos", bruta, sinFijos, ClaseDeEscalon.Resta),
            ("Gastos variables", sinFijos, neta, ClaseDeEscalon.Resta),
            (neta < 0 ? "Pérdida" : "Le quedaron", 0, neta, ClaseDeEscalon.Resultado),
        ];

        decimal minimo = pasos.Min(p => Math.Min(p.Antes, p.Despues));
        decimal recorrido = pasos.Max(p => Math.Max(p.Antes, p.Despues)) - minimo;
        return [.. pasos.Select(p => new EscalonDeBalance(
            p.Nombre,
            FormatoMoneda.Formatear(p.Despues - p.Antes),
            Parte(Math.Min(p.Antes, p.Despues) - minimo, recorrido),
            Parte(Math.Abs(p.Despues - p.Antes), recorrido),
            p.Clase,
            Negativo: p.Clase is ClaseDeEscalon.Subtotal or ClaseDeEscalon.Resultado && p.Despues < 0))];
    }

    // Los pesos se cortan hacia el cero: "ganó $ 17" no puede ser más de lo que ganó. Nulo sin ventas.
    public static DeCadaCien? DeCadaCien(Money ventas, Money ganancia)
    {
        if (ventas <= Money.Cero)
        {
            return null;
        }

        bool perdio = ganancia < Money.Cero;
        decimal exactos = Math.Abs(ganancia.Valor) * 100 / ventas.Valor;
        decimal enteros = decimal.Truncate(exactos);
        string cantidad = exactos is > 0 and < 1 ? "menos de $ 1" : FormatoMoneda.Formatear(enteros);
        return new DeCadaCien(
            (int)Math.Min(enteros, 100), $"De cada $ 100 que vendió, {(perdio ? "perdió" : "ganó")} {cantidad}", perdio);
    }

    public static IReadOnlyList<BarraHorizontal> PorMonto(IReadOnlyList<MontoPorEtiqueta> montos)
    {
        ArgumentNullException.ThrowIfNull(montos);
        decimal maximo = montos.Select(m => m.Monto).DefaultIfEmpty().Max();
        return [.. montos.Select(m => new BarraHorizontal(
            m.Etiqueta, FormatoMoneda.FormatearPromedio(m.Monto), Nota: null, Parte(m.Monto, maximo)))];
    }

    // Los porcentajes suman cien: el canal que más vendió recibe lo que se gane o se pierda al redondear.
    public static IReadOnlyList<BarraHorizontal> PorCanal(IReadOnlyList<VentasPorCanal> canales)
    {
        ArgumentNullException.ThrowIfNull(canales);
        var barras = PorMonto([.. canales.Select(c => new MontoPorEtiqueta(c.Canal, c.Monto))]);
        decimal total = canales.Sum(c => c.Monto);
        if (total <= 0)
        {
            return barras;
        }

        int[] porcentajes = [.. canales.Select(c => (int)Math.Round(c.Monto * 100 / total, MidpointRounding.AwayFromZero))];
        int mayor = canales.Index().MaxBy(c => c.Item.Monto).Index;
        porcentajes[mayor] += 100 - porcentajes.Sum();
        return [.. barras.Select((b, i) => b with { Nota = FormatoPorcentaje.Formatear(porcentajes[i]) })];
    }

    public static IReadOnlyList<BarraComparada> Comparar(string nombre, decimal ganancia, string nombreAnterior, decimal anterior)
    {
        decimal maximo = Math.Max(Math.Abs(ganancia), Math.Abs(anterior));
        return [Barra(nombre, ganancia, esAnterior: false), Barra(nombreAnterior, anterior, esAnterior: true)];

        BarraComparada Barra(string de, decimal monto, bool esAnterior) =>
            new(de, FormatoMoneda.Formatear(monto), Parte(Math.Abs(monto), maximo), monto < 0, esAnterior);
    }

    private static double Parte(decimal valor, decimal maximo) => valor <= 0 || maximo <= 0 ? 0 : (double)(valor / maximo);
}
