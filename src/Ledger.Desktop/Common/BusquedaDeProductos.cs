using Ledger.Application.Productos;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Common;

// Todas las pantallas buscan igual: por parte del nombre o del código, sin tildes ni mayúsculas.
public static class BusquedaDeProductos
{
    public static bool Coincide(ProductoResumen producto, string escrito, bool tambienEnCategoria = false)
    {
        ArgumentNullException.ThrowIfNull(producto);
        string texto = TextoDeBusqueda.Normalizar(escrito);
        return Contiene(producto.Nombre) || Contiene(producto.Codigo) || (tambienEnCategoria && Contiene(producto.Categoria));

        bool Contiene(string? dato) => TextoDeBusqueda.Normalizar(dato).Contains(texto, StringComparison.Ordinal);
    }

    // Un lector de barras escribe el código completo: manda sobre los que solo lo contienen.
    public static bool EsSuCodigo(ProductoResumen producto, string escrito)
    {
        ArgumentNullException.ThrowIfNull(producto);
        ArgumentNullException.ThrowIfNull(escrito);
        return string.Equals(producto.Codigo, escrito.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    // El de ese código, los que empiezan por lo escrito, los que tienen una palabra que empieza así y los demás; en cada
    // grupo, por nombre. Sin nada escrito quedan como llegaron.
    public static IReadOnlyList<T> Buscar<T>(IEnumerable<T> todos, Func<T, ProductoResumen> producto, string escrito)
    {
        string texto = TextoDeBusqueda.Normalizar(escrito);
        var encontrados = todos.Where(t => Coincide(producto(t), escrito));
        return texto.Length == 0
            ? [.. encontrados]
            :
            [
                .. encontrados
                    .OrderByDescending(t => EsSuCodigo(producto(t), escrito))
                    .ThenBy(t => Lejania(TextoDeBusqueda.Normalizar(producto(t).Nombre), texto))
                    .ThenBy(t => producto(t).Nombre, StringComparer.CurrentCulture),
            ];
    }

    // 0 si el nombre empieza por el texto, 1 si una de sus palabras empieza así y 2 si no.
    private static int Lejania(string nombre, string texto)
    {
        for (int i = nombre.IndexOf(texto, StringComparison.Ordinal); i >= 0; i = nombre.IndexOf(texto, i + 1, StringComparison.Ordinal))
        {
            if (i == 0 || !char.IsLetterOrDigit(nombre[i - 1]))
            {
                return i == 0 ? 0 : 1;
            }
        }

        return 2;
    }
}
