using Treoven.Domain.Common;
using Treoven.Domain.Ventas;

namespace Treoven.Application.Ventas;

internal static class BusquedaDeFormaDePago
{
    public static async Task<Resultado<FormaDePago>> BuscarFormaDePagoAsync(
        this IVentaRepository repositorio, Guid metodoPagoId, CancellationToken cancellationToken)
    {
        var metodo = (await repositorio.ListarMetodosPagoActivosAsync(cancellationToken)).FirstOrDefault(m => m.Id == metodoPagoId);
        return metodo is null
            ? Resultado.Fallo<FormaDePago>(Venta.FaltaElMetodoDePago)
            : Resultado.Exito(new FormaDePago(metodo.Id, metodo.EsEfectivo));
    }
}
