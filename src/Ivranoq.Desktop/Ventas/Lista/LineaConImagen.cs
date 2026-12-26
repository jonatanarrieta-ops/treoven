using Ivranoq.Application.Productos;
using Ivranoq.Application.Ventas;

namespace Ivranoq.Desktop.Ventas.Lista;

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
