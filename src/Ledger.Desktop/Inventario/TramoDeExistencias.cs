using Ledger.Application.Inventario;
using Ledger.Domain.Inventario;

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

        // Con el stock inicial nace el producto: antes no hay nada que dibujar. Si se creó sin unidades no lo tiene, y lo
        // primero es una compra que sube desde cero.
        bool empiezaConElProducto = kardex.Movimientos is [.., { Tipo: TipoMovimiento.StockInicial }];
        var inicio = desde?.ToDateTime(TimeOnly.MinValue) ?? puntos.FirstOrDefault()?.Fecha;
        if (inicio is DateTime momento && !empiezaConElProducto)
        {
            puntos.Insert(0, new PuntoDeExistencias(momento, kardex.StockAlEmpezar));
        }

        return new TramoDeExistencias(puntos, puntos.Count > 0 ? puntos[0].Fecha : fin, fin);
    }
}
