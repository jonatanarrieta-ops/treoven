using Treoven.Application.Inventario;
using Treoven.Desktop.Common;
using Treoven.Desktop.Inventario;

namespace Treoven.Desktop.Productos;

public sealed record MovimientoDeFicha(SentidoDeMovimiento Sentido, string Titulo, string Cuando, string Cambio)
{
    public static MovimientoDeFicha De(MovimientoDeKardex movimiento, DateOnly hoy)
    {
        ArgumentNullException.ThrowIfNull(movimiento);
        return new MovimientoDeFicha(
            Sentidos.De(movimiento), TextoDeMovimiento.Titulo(movimiento), CuandoFue(movimiento.Fecha, hoy), CambioDe(movimiento));
    }

    private static string CuandoFue(DateTime fecha, DateOnly hoy)
    {
        var dia = DateOnly.FromDateTime(fecha);
        return dia >= hoy.AddDays(-1) ? FechasEnTexto.Momento(fecha, hoy) : FechasEnTexto.DiaCorto(dia, hoy);
    }

    private static string CambioDe(MovimientoDeKardex movimiento)
    {
        string queda = $"{(movimiento.StockResultante == 1 ? "queda" : "quedan")} {movimiento.StockResultante:N0}";
        return movimiento.Cantidad == 0 ? queda : $"{movimiento.Cantidad:+#,0;−#,0} · {queda}";
    }
}
