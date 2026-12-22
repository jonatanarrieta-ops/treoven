using Ledger.Application.Inicio;

namespace Ledger.Desktop.Inicio;

// Avance: qué parte del mínimo queda, de 0 a 100.
public sealed record FilaPorReponer(string Nombre, string? RutaMiniatura, string Queda, double Avance, bool Agotado)
{
    public static FilaPorReponer De(ProductoPorReponer producto, string? rutaMiniatura)
    {
        ArgumentNullException.ThrowIfNull(producto);
        if (producto.Stock <= 0 || producto.Minimo is not int minimo)
        {
            return new FilaPorReponer(producto.Nombre, rutaMiniatura, "Agotado", 0, Agotado: true);
        }

        string verbo = producto.Stock == 1 ? "Queda" : "Quedan";
        return new FilaPorReponer(
            producto.Nombre, rutaMiniatura, $"{verbo} {producto.Stock} de {minimo}", 100d * producto.Stock / minimo, Agotado: false);
    }
}
