using System.Globalization;
using Ledger.Application.Caja;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Caja;

// Cuantos: "2 cuadraron, 2 no"; vacío si ese mes no se cerró ninguna.
public sealed record MesDeCaja(string Titulo, string Cuantos)
{
    // Ni los días sin caja ni las que siguen abiertas cuadraron o dejaron de cuadrar.
    public static MesDeCaja De(DateOnly dia, DateOnly hoy, IEnumerable<DiaDeCaja> cajas)
    {
        var diferencias = cajas.Select(EstadoDelDia.DiferenciaDe).OfType<decimal>().ToList();
        int cuadraron = diferencias.Count(d => d == 0m);
        return new(FechasEnTexto.Mes(dia, hoy), Contar(cuadraron, diferencias.Count - cuadraron));
    }

    private static string Contar(int cuadraron, int noCuadraron) => (cuadraron, noCuadraron) switch
    {
        (0, 0) => string.Empty,
        (0, 1) => "1 no cuadró",
        (0, _) => $"{noCuadraron} no cuadraron",
        (_, 0) => EnFrase(cuadraron),
        _ => $"{EnFrase(cuadraron)}, {noCuadraron} no",
    };

    private static string EnFrase(int cuadraron) => cuadraron == 1 ? "1 cuadró" : $"{cuadraron} cuadraron";
}

// Un día de "Días anteriores", con caja o sin ella. Cuenta: lo que se ve al elegirlo.
public sealed record FilaDeDia(DateOnly Dia, MesDeCaja Mes, string Titulo, string Detalle, CuentaDelDia Cuenta)
{
    public string DiaDeLaSemana => FechasEnTexto.DiaDeLaSemana(Dia);

    // Con lo que se busca al escribir sobre la lista.
    public string Fecha => Cuenta.Fecha;

    public EstadoDelDia Estado => Cuenta.Estado;

    // Lo que dice un lector de pantalla al recorrer la lista.
    public string Lectura => $"{Fecha}, {EnMedio(Titulo)}, {EnMedio(Estado.Texto)}, {Detalle}";

    // Del más reciente al más antiguo. La de hoy sale cuando ya está cerrada: mientras tanto se ve en Caja.
    public static IReadOnlyList<FilaDeDia> De(HistorialDeCaja historial, DateOnly hoy)
    {
        ArgumentNullException.ThrowIfNull(historial);
        var cajas = historial.Dias.Where(d => d.Dia != hoy || d.Cerrada is not null).ToLookup(d => InicioDelMes(d.Dia));
        var sinCaja = historial.SinCaja.ToLookup(d => InicioDelMes(d.Dia));
        return
        [
            .. cajas.Select(m => m.Key).Union(sinCaja.Select(m => m.Key)).OrderDescending().SelectMany(inicio =>
            {
                var mes = MesDeCaja.De(inicio, hoy, cajas[inicio]);
                return cajas[inicio].Select(d => De(d, mes, hoy))
                    .Concat(sinCaja[inicio].Select(d => De(d, mes, hoy)))
                    .OrderByDescending(f => f.Dia);
            }),
        ];
    }

    private static FilaDeDia De(DiaDeCaja dia, MesDeCaja mes, DateOnly hoy)
    {
        var cuenta = CuentaDelDia.De(dia, hoy);
        return new(
            dia.Dia,
            mes,
            dia.Contado is null ? $"Debía haber {cuenta.Debia}" : $"Contó {cuenta.Contado}",
            dia.Nota ?? cuenta.Horario,
            cuenta);
    }

    private static FilaDeDia De(DiaSinCaja dia, MesDeCaja mes, DateOnly hoy)
    {
        var cuenta = CuentaDelDia.De(dia, hoy);
        return new(dia.Dia, mes, $"Efectivo del día {FormatoMoneda.FormatearPromedio(dia.Efectivo)}", cuenta.Horario, cuenta);
    }

    private static DateOnly InicioDelMes(DateOnly dia) => new(dia.Year, dia.Month, 1);

    private static string EnMedio(string texto) => char.ToLower(texto[0], CultureInfo.CurrentCulture) + texto[1..];
}
