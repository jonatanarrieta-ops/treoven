using Ledger.Application.Productos;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Compras;

public sealed record ProductoPorComprar(ProductoResumen Producto, FotoDeMuestra Foto)
{
    public string EnLaTienda => Producto.StockActual > 0 ? $"Hay {Producto.StockActual:N0} en la tienda" : "No hay en la tienda";

    public string Lectura => $"Agregar {Producto.Nombre}. {EnLaTienda}";
}
