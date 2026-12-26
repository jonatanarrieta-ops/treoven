using Ivranoq.Domain.Common;
using Ivranoq.Domain.Configuracion;

namespace Ivranoq.Application.Ventas;

public interface IDocumentoDeRecibo
{
    // Si no puede escribir lanza IOException o UnauthorizedAccessException, y el archivo anterior queda igual.
    Task<string> GuardarAsync(Recibo recibo, FormatoDeRecibo formato, CancellationToken cancellationToken = default);
}

public interface IServicioDeRecibos
{
    // Con pagoId nulo crea el recibo de la venta.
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
            return Resultado.Fallo<string>(ServicioDeVentas.NoExiste);
        }

        var recibo = pagoId is { } pago ? Recibo.DelAbono(venta, pago) : Recibo.DeLaVenta(venta);
        return Resultado.Exito(await documento.GuardarAsync(recibo, formato, cancellationToken));
    }
}
