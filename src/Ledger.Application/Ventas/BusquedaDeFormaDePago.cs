using Ledger.Domain.Common;
using Ledger.Domain.Ventas;

namespace Ledger.Application.Ventas;

internal static class BusquedaDeFormaDePago
{
    // Solo entre los métodos activos, con la marca de efectivo que tienen ahora.
    public static async Task<Resultado<FormaDePago>> BuscarFormaDePagoAsync(
        this IVentaRepository repositorio, Guid metodoPagoId, CancellationToken cancellationToken)
    {
        var metodo = (await repositorio.ListarMetodosPagoActivosAsync(cancellationToken)).FirstOrDefault(m => m.Id == metodoPagoId);
        return metodo is null
            ? Resultado.Fallo<FormaDePago>("Elija el método de pago.")
            : Resultado.Exito(new FormaDePago(metodo.Id, metodo.EsEfectivo));
    }
}
