namespace Ivranoq.Domain.Productos;

public static class Rotacion
{
    public const int DiasQuieto = 60;

    public static bool EstaQuieto(DateOnly ultimaVentaOCreacion, int stock, DateOnly hoy) =>
        stock > 0 && hoy.DayNumber - ultimaVentaOCreacion.DayNumber >= DiasQuieto;
}
