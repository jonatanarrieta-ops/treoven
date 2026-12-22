using Ledger.Domain.Common;

namespace Ledger.Domain.Productos;

// Lo que gana cada unidad, como parte de su precio de venta.
public static class Rentabilidad
{
    public const int MinimoAceptable = 25;

    // Hacia abajo, para que un 24,9 % no se lea como el 25 % que no alcanza. Sin precio de venta no hay de qué sacarla.
    // Un precio de $ 1 en algo que costó millones se sale de un entero: se deja en el menor que cabe.
    public static int? Porcentaje(Money costo, Money precioVenta) =>
        precioVenta == Money.Cero
            ? null
            : (int)Math.Max(int.MinValue, Math.Floor((precioVenta - costo).Valor * 100 / precioVenta.Valor));

    public static bool EsBaja(Money costo, Money precioVenta) =>
        (precioVenta - costo).Valor * 100 < precioVenta.Valor * MinimoAceptable;
}
