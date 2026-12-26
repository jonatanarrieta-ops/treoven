using Ivranoq.Domain.Common;
using Ivranoq.Domain.Productos;

namespace Ivranoq.Application.Productos;

public sealed record ProductoEnBodega(
    ProductoResumen Producto, DateTime Creado, DateTime? UltimaVenta, int VendidasEnElPeriodo, bool Quieto)
{
    public int? Ganancia => Rentabilidad.Porcentaje(Money.De(Producto.Costo), Money.De(Producto.PrecioVenta));

    public bool GananciaBaja => Rentabilidad.EsBaja(Money.De(Producto.Costo), Money.De(Producto.PrecioVenta));
}

public interface IConsultaDeBodega
{
    Task<IReadOnlyList<ProductoEnBodega>> ListarAsync(DateOnly hoy, CancellationToken cancellationToken);
}
