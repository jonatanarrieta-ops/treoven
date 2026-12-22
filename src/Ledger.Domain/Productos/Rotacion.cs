namespace Ledger.Domain.Productos;

public static class Rotacion
{
    public const int DiasQuieto = 60;

    // Un producto que nunca se ha vendido se cuenta desde que se creó.
    public static bool EstaQuieto(DateOnly ultimaVentaOCreacion, int stock, DateOnly hoy) =>
        stock > 0 && hoy.DayNumber - ultimaVentaOCreacion.DayNumber >= DiasQuieto;
}
