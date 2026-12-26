using Ivranoq.Domain.Common;

namespace Ivranoq.Domain.Productos;

public static class Rentabilidad
{
    public const int MinimoAceptable = 25;

    // Se redondea hacia abajo para que un 24,9 % no se lea como el 25 % que no alcanza.
    // Con un precio de $ 1 en algo que costó millones el resultado no cabe en un entero, y se deja en el menor posible.
    public static int? Porcentaje(Money costo, Money precioVenta) =>
        precioVenta == Money.Cero
            ? null
            : (int)Math.Max(int.MinValue, Math.Floor((precioVenta - costo).Valor * 100 / precioVenta.Valor));

    public static bool EsBaja(Money costo, Money precioVenta) =>
        (precioVenta - costo).Valor * 100 < precioVenta.Valor * MinimoAceptable;
}
