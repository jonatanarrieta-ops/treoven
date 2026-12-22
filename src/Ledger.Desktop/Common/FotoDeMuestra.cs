using Ledger.Application.Productos;

namespace Ledger.Desktop.Common;

// La foto de uno de los productos de una venta o de una compra.
public sealed record FotoDeMuestra(string Nombre, string? RutaMiniatura)
{
    public static FotoDeMuestra De(ProductoDeMuestra producto, IAlmacenDeImagenes imagenes)
    {
        ArgumentNullException.ThrowIfNull(producto);
        ArgumentNullException.ThrowIfNull(imagenes);
        return new(producto.Nombre, producto.ImagenId is null ? null : imagenes.RutaMiniatura(producto.ImagenId));
    }

    // Es lo que lee un lector de pantalla.
    public override string ToString() => Nombre;
}
