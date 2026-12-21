using Ledger.Domain.Common;
using Ledger.Domain.Productos;

namespace Ledger.Domain.Ventas;

public sealed class VentaLinea : Entidad
{
    internal VentaLinea(Producto producto, int cantidad, Money precioUnitario)
    {
        PresentacionId = producto.PresentacionUnica.Id;
        NombreProducto = producto.Nombre;
        Cantidad = cantidad;
        PrecioUnitario = precioUnitario;
        CostoUnitario = producto.Costo;
    }

    private VentaLinea()
    {
        NombreProducto = string.Empty;
    }

    public Guid VentaId { get; private set; }

    public Guid PresentacionId { get; private set; }

    // Nombre, precio y costo tal como eran al vender: cambiar el producto después no altera el historial.
    public string NombreProducto { get; private set; }

    public int Cantidad { get; private set; }

    public Money PrecioUnitario { get; private set; }

    public Money CostoUnitario { get; private set; }

    public Money Subtotal => PrecioUnitario * Cantidad;
}
