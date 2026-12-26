using Treoven.Domain.Common;
using Treoven.Domain.Productos;

namespace Treoven.Domain.Ventas;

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

    // El nombre, el precio y el costo quedan como eran al vender, aunque el producto cambie después.
    public string NombreProducto { get; private set; }

    public int Cantidad { get; private set; }

    public Money PrecioUnitario { get; private set; }

    public Money CostoUnitario { get; private set; }

    public Money Subtotal => PrecioUnitario * Cantidad;
}
