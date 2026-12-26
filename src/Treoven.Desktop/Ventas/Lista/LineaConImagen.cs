using Treoven.Application.Productos;
using Treoven.Application.Ventas;

namespace Treoven.Desktop.Ventas.Lista;

public sealed record LineaConImagen(LineaVendida Linea, string? RutaMiniatura, string? RutaImagen)
{
    public static LineaConImagen De(LineaVendida linea, IAlmacenDeImagenes imagenes)
    {
        ArgumentNullException.ThrowIfNull(linea);
        ArgumentNullException.ThrowIfNull(imagenes);

        return linea.ImagenId is { } id
            ? new LineaConImagen(linea, imagenes.RutaMiniatura(id), imagenes.RutaDetalle(id))
            : new LineaConImagen(linea, null, null);
    }
}
