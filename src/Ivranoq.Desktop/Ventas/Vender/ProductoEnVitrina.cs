using Ivranoq.Application.Productos;
using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Ventas.Vender;

public sealed record ProductoEnVitrina(ProductoResumen Producto, string? RutaImagen)
{
    public bool Agotado => Producto.StockActual <= 0;

    public string? AvisoDeStock =>
        Agotado ? "Agotado"
        : !Producto.StockBajo ? null
        : Producto.StockActual == 1 ? "Queda 1"
        : $"Quedan {Producto.StockActual}";

    public string Descripcion =>
        $"{Producto.Nombre}, {FormatoMoneda.Formatear(Producto.PrecioVenta)}, {Producto.StockActual} {(Producto.StockActual == 1 ? "disponible" : "disponibles")}";
}
