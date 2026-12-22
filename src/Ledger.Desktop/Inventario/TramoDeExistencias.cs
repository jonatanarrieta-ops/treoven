using Ledger.Application.Inventario;

namespace Ledger.Desktop.Inventario;

// Cuántas unidades hubo en cada momento del periodo, de punta a punta: es lo que dibuja el gráfico.
public sealed record TramoDeExistencias(IReadOnlyList<PuntoDeExistencias> Puntos, DateTime Desde, DateTime Hasta)
{
    public static TramoDeExistencias De(KardexDeProducto kardex, DateOnly? desde, DateOnly? hasta, DateTime ahora)
    {
        ArgumentNullException.ThrowIfNull(kardex);
        List<PuntoDeExistencias> puntos =
            [.. kardex.Movimientos.Reverse().Select(m => new PuntoDeExistencias(m.Fecha, m.StockResultante))];
        var fin = hasta is DateOnly dia && dia < DateOnly.FromDateTime(ahora) ? dia.ToDateTime(TimeOnly.MaxValue) : ahora;

        // Si el primer movimiento del producto está en el periodo, lo de antes no existía y se empieza en él.
        bool empiezaConElProducto = kardex.Movimientos is [.., { CostoAnterior: null }];
        if (desde is DateOnly inicio && !empiezaConElProducto)
        {
            puntos.Insert(0, new PuntoDeExistencias(inicio.ToDateTime(TimeOnly.MinValue), kardex.StockAlEmpezar));
        }

        return new TramoDeExistencias(puntos, puntos.Count > 0 ? puntos[0].Fecha : fin, fin);
    }
}
