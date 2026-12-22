using Ledger.Application.Productos;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Ventas.Vender;

public sealed record ProductoEnVitrina(ProductoResumen Producto, string? RutaImagen)
{
    public bool Agotado => Producto.StockActual <= 0;

    // Nulo mientras no haya que avisar nada.
    public string? AvisoDeStock =>
        Agotado ? "Agotado"
        : !Producto.StockBajo ? null
        : Producto.StockActual == 1 ? "Queda 1"
        : $"Quedan {Producto.StockActual}";

    // Lo que dice de la ficha un lector de pantalla.
    public string Descripcion =>
        $"{Producto.Nombre}, {FormatoMoneda.Formatear(Producto.PrecioVenta)}, {Producto.StockActual} {(Producto.StockActual == 1 ? "disponible" : "disponibles")}";
}
