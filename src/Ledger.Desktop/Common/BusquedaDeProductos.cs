using Ledger.Application.Productos;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Common;

// Vender y Nueva compra buscan igual: por parte del nombre, sin tildes ni mayúsculas, o por parte del código.
public static class BusquedaDeProductos
{
    public static bool Coincide(ProductoResumen producto, string escrito)
    {
        ArgumentNullException.ThrowIfNull(producto);
        ArgumentNullException.ThrowIfNull(escrito);
        string texto = TextoDeBusqueda.Normalizar(escrito);
        return texto.Length == 0
            || TextoDeBusqueda.Normalizar(producto.Nombre).Contains(texto, StringComparison.Ordinal)
            || (producto.Codigo?.Contains(escrito.Trim(), StringComparison.OrdinalIgnoreCase) ?? false);
    }

    // Un lector de barras escribe el código completo: manda sobre los que solo lo contienen.
    public static bool EsSuCodigo(ProductoResumen producto, string escrito)
    {
        ArgumentNullException.ThrowIfNull(producto);
        ArgumentNullException.ThrowIfNull(escrito);
        return string.Equals(producto.Codigo, escrito.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
