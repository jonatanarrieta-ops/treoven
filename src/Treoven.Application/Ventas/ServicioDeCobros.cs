using Treoven.Domain.Common;
using Treoven.Domain.Ventas;

namespace Treoven.Application.Ventas;

public interface IServicioDeCobros
{
    Task<Resultado<Guid>> RegistrarAbonoAsync(
        Guid ventaId, decimal monto, Guid metodoPagoId, DateOnly fecha, CancellationToken cancellationToken = default);

    Task<Resultado<Guid>> SaldarAsync(Guid ventaId, Guid metodoPagoId, DateOnly fecha, CancellationToken cancellationToken = default);

    Task<Resultado> AnularAbonoAsync(Guid ventaId, Guid pagoId, string? motivo, CancellationToken cancellationToken = default);
}

public sealed class ServicioDeCobros(IVentaRepository repositorio, TimeProvider reloj) : IServicioDeCobros
{
    public Task<Resultado<Guid>> RegistrarAbonoAsync(
        Guid ventaId, decimal monto, Guid metodoPagoId, DateOnly fecha, CancellationToken cancellationToken = default) =>
        CobrarAsync(
            ventaId, metodoPagoId, (venta, forma, ahora) => venta.RegistrarAbono(Money.De(monto), forma, fecha, ahora), cancellationToken);

    public Task<Resultado<Guid>> SaldarAsync(
        Guid ventaId, Guid metodoPagoId, DateOnly fecha, CancellationToken cancellationToken = default) =>
        CobrarAsync(ventaId, metodoPagoId, (venta, forma, ahora) => venta.Saldar(forma, fecha, ahora), cancellationToken);

    public async Task<Resultado> AnularAbonoAsync(
        Guid ventaId, Guid pagoId, string? motivo, CancellationToken cancellationToken = default)
    {
        var venta = await repositorio.ObtenerAsync(ventaId, cancellationToken);
        if (venta is null)
        {
            return Resultado.Fallo(ServicioDeVentas.NoExiste);
        }

        var resultado = venta.AnularAbono(pagoId, motivo, reloj.GetLocalNow().DateTime);
        if (resultado.EsExitoso)
        {
            await repositorio.GuardarCambiosAsync(venta, [], [], cancellationToken);
        }

        return resultado;
    }

    private async Task<Resultado<Guid>> CobrarAsync(
        Guid ventaId, Guid metodoPagoId, Func<Venta, FormaDePago, DateTime, Resultado<Pago>> cobrar,
        CancellationToken cancellationToken)
    {
        var forma = await repositorio.BuscarFormaDePagoAsync(metodoPagoId, cancellationToken);
        if (!forma.EsExitoso)
        {
            return Resultado.Fallo<Guid>(forma.Error!);
        }

        var venta = await repositorio.ObtenerAsync(ventaId, cancellationToken);
        if (venta is null)
        {
            return Resultado.Fallo<Guid>(ServicioDeVentas.NoExiste);
        }

        var resultado = cobrar(venta, forma.Valor, reloj.GetLocalNow().DateTime);
        if (!resultado.EsExitoso)
        {
            return Resultado.Fallo<Guid>(resultado.Error!);
        }

        await repositorio.GuardarCambiosAsync(venta, [], [], cancellationToken);
        return Resultado.Exito(resultado.Valor.Id);
    }
}
