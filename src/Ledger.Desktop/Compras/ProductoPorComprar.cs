using Ledger.Application.Productos;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Compras;

// Un producto que se puede agregar a la compra.
public sealed record ProductoPorComprar(ProductoResumen Producto, FotoDeMuestra Foto)
{
    public string EnLaTienda => Producto.StockActual > 0 ? $"Hay {Producto.StockActual:N0} en la tienda" : "No hay en la tienda";

    // Lo que dice del resultado un lector de pantalla.
    public string Lectura => $"Agregar {Producto.Nombre}. {EnLaTienda}";
}
