using Ledger.Domain.Common;
using Ledger.Domain.Productos;

namespace Ledger.Application.Productos;

// Un producto con lo que se ha vendido de él. El periodo son los últimos Rotacion.DiasQuieto días.
public sealed record ProductoEnBodega(
    ProductoResumen Producto, DateTime Creado, DateTime? UltimaVenta, int VendidasEnElPeriodo, bool Quieto)
{
    public int? Ganancia => Rentabilidad.Porcentaje(Money.De(Producto.Costo), Money.De(Producto.PrecioVenta));

    public bool GananciaBaja => Rentabilidad.EsBaja(Money.De(Producto.Costo), Money.De(Producto.PrecioVenta));
}

public interface IConsultaDeBodega
{
    // Todos, también los inactivos, por nombre.
    Task<IReadOnlyList<ProductoEnBodega>> ListarAsync(DateOnly hoy, CancellationToken cancellationToken);
}
