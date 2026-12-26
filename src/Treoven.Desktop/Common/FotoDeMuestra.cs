using Treoven.Application.Productos;

namespace Treoven.Desktop.Common;

public sealed record FotoDeMuestra(string Nombre, string? RutaMiniatura)
{
    public static FotoDeMuestra De(ProductoDeMuestra producto, IAlmacenDeImagenes imagenes)
    {
        ArgumentNullException.ThrowIfNull(producto);
        ArgumentNullException.ThrowIfNull(imagenes);
        return new(producto.Nombre, producto.ImagenId is null ? null : imagenes.RutaMiniatura(producto.ImagenId));
    }

    // Este es el texto que lee un lector de pantalla.
    public override string ToString() => Nombre;
}
