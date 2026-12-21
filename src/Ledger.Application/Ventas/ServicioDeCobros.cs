using Ledger.Domain.Common;
using Ledger.Domain.Ventas;

namespace Ledger.Application.Ventas;

public interface IServicioDeCobros
{
    Task<Resultado> RegistrarAbonoAsync(
        int ventaId, decimal monto, int metodoPagoId, DateOnly fecha, CancellationToken cancellationToken = default);

    Task<Resultado> SaldarAsync(int ventaId, int metodoPagoId, DateOnly fecha, CancellationToken cancellationToken = default);

    Task<Resultado> AnularAbonoAsync(int ventaId, int pagoId, string? motivo, CancellationToken cancellationToken = default);
}

public sealed class ServicioDeCobros(IVentaRepository repositorio, TimeProvider reloj) : IServicioDeCobros
{
    public Task<Resultado> RegistrarAbonoAsync(
        int ventaId, decimal monto, int metodoPagoId, DateOnly fecha, CancellationToken cancellationToken = default) =>
        CobrarAsync(ventaId, metodoPagoId, (venta, ahora) => venta.RegistrarAbono(Money.De(monto), metodoPagoId, fecha, ahora), cancellationToken);

    public Task<Resultado> SaldarAsync(
        int ventaId, int metodoPagoId, DateOnly fecha, CancellationToken cancellationToken = default) =>
        CobrarAsync(ventaId, metodoPagoId, (venta, ahora) => venta.Saldar(metodoPagoId, fecha, ahora), cancellationToken);

    public async Task<Resultado> AnularAbonoAsync(
        int ventaId, int pagoId, string? motivo, CancellationToken cancellationToken = default)
    {
        var venta = await repositorio.ObtenerAsync(ventaId, cancellationToken);
        if (venta is null)
        {
            return Resultado.Fallo("La venta no existe.");
        }

        var resultado = venta.AnularAbono(pagoId, motivo, reloj.GetLocalNow().DateTime);
        if (resultado.EsExitoso)
        {
            await repositorio.GuardarCambiosAsync(venta, [], [], cancellationToken);
        }

        return resultado;
    }

    private async Task<Resultado> CobrarAsync(
        int ventaId, int metodoPagoId, Func<Venta, DateTime, Resultado<Pago>> cobrar, CancellationToken cancellationToken)
    {
        if ((await repositorio.ListarMetodosPagoActivosAsync(cancellationToken)).All(m => m.Id != metodoPagoId))
        {
            return Resultado.Fallo("Elija el método de pago.");
        }

        var venta = await repositorio.ObtenerAsync(ventaId, cancellationToken);
        if (venta is null)
        {
            return Resultado.Fallo("La venta no existe.");
        }

        var resultado = cobrar(venta, reloj.GetLocalNow().DateTime);
        if (!resultado.EsExitoso)
        {
            return Resultado.Fallo(resultado.Error!);
        }

        await repositorio.GuardarCambiosAsync(venta, [], [], cancellationToken);
        return Resultado.Exito();
    }
}
