using Ledger.Application.Inventario;
using Ledger.Desktop.Common;
using Ledger.Desktop.Inventario;
using Ledger.Domain.Inventario;

namespace Ledger.Desktop.Productos;

public enum SentidoDeMovimiento
{
    Entra,
    Sale,
    Ajuste,
}

// Un movimiento reciente, como se ve en la ficha del producto.
public sealed record MovimientoDeFicha(SentidoDeMovimiento Sentido, string Titulo, string Cuando, string Cambio)
{
    public static MovimientoDeFicha De(MovimientoDeKardex movimiento, DateOnly hoy)
    {
        ArgumentNullException.ThrowIfNull(movimiento);
        var sentido = movimiento.Tipo switch
        {
            TipoMovimiento.AjustePositivo or TipoMovimiento.AjusteNegativo or TipoMovimiento.AjusteDeCosto => SentidoDeMovimiento.Ajuste,
            _ => movimiento.Cantidad < 0 ? SentidoDeMovimiento.Sale : SentidoDeMovimiento.Entra,
        };
        return new MovimientoDeFicha(sentido, TextoDeMovimiento.Titulo(movimiento), CuandoFue(movimiento.Fecha, hoy), CambioDe(movimiento));
    }

    // La hora solo ayuda a reconocer los de estos días.
    private static string CuandoFue(DateTime fecha, DateOnly hoy)
    {
        var dia = DateOnly.FromDateTime(fecha);
        return dia >= hoy.AddDays(-1) ? FechasEnTexto.Momento(fecha, hoy) : FechasEnTexto.DiaCorto(dia, hoy);
    }

    // "−2 · quedan 12". Un cambio de precio real no mueve unidades.
    private static string CambioDe(MovimientoDeKardex movimiento)
    {
        string queda = $"{(movimiento.StockResultante == 1 ? "queda" : "quedan")} {movimiento.StockResultante:N0}";
        return movimiento.Cantidad == 0 ? queda : $"{movimiento.Cantidad:+#,0;−#,0} · {queda}";
    }
}
