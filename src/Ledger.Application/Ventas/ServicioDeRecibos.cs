using Ledger.Domain.Common;
using Ledger.Domain.Configuracion;

namespace Ledger.Application.Ventas;

public interface IDocumentoDeRecibo
{
    // Devuelve la ruta. Si no se puede escribir lanza IOException o UnauthorizedAccessException y el archivo anterior queda igual.
    Task<string> GuardarAsync(Recibo recibo, FormatoDeRecibo formato, CancellationToken cancellationToken = default);
}

public interface IServicioDeRecibos
{
    // PagoId nulo: el de la venta. Lee la venta cada vez, así que nunca sale con datos viejos.
    Task<Resultado<string>> CrearAsync(
        Guid ventaId, Guid? pagoId, FormatoDeRecibo formato, CancellationToken cancellationToken = default);
}

public sealed class ServicioDeRecibos(IConsultaDeVentas consulta, IDocumentoDeRecibo documento) : IServicioDeRecibos
{
    public async Task<Resultado<string>> CrearAsync(
        Guid ventaId, Guid? pagoId, FormatoDeRecibo formato, CancellationToken cancellationToken = default)
    {
        var venta = await consulta.ObtenerDetalleAsync(ventaId, cancellationToken);
        if (venta is null)
        {
            return Resultado.Fallo<string>("La venta no existe.");
        }

        var recibo = pagoId is { } pago ? Recibo.DelAbono(venta, pago) : Recibo.DeLaVenta(venta);
        return Resultado.Exito(await documento.GuardarAsync(recibo, formato, cancellationToken));
    }
}
