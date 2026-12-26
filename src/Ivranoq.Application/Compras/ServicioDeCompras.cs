using Ivranoq.Application.Productos;
using Ivranoq.Domain.Common;
using Ivranoq.Domain.Compras;

namespace Ivranoq.Application.Compras;

public sealed record CompraRegistrada(Guid Id, int Numero);

public interface IServicioDeCompras
{
    Task<IReadOnlyList<OpcionDeLista>> ListarProveedoresAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CompraResumen>> BuscarAsync(FiltroCompras filtro, CancellationToken cancellationToken = default);

    Task<bool> HayComprasAsync(CancellationToken cancellationToken = default);

    Task<CompraDetalle?> ObtenerAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Resultado<CompraRegistrada>> RegistrarAsync(NuevaCompra datos, CancellationToken cancellationToken = default);

    Task<Resultado> AnularAsync(Guid id, string? motivo, CancellationToken cancellationToken = default);
}

public sealed class ServicioDeCompras(ICompraRepository repositorio, TimeProvider reloj) : IServicioDeCompras
{
    public Task<IReadOnlyList<OpcionDeLista>> ListarProveedoresAsync(CancellationToken cancellationToken = default) =>
        repositorio.ListarProveedoresAsync(cancellationToken);

    public Task<IReadOnlyList<CompraResumen>> BuscarAsync(
        FiltroCompras filtro, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filtro);
        return repositorio.BuscarAsync(filtro, cancellationToken);
    }

    public Task<bool> HayComprasAsync(CancellationToken cancellationToken = default) =>
        repositorio.HayComprasAsync(cancellationToken);

    public Task<CompraDetalle?> ObtenerAsync(Guid id, CancellationToken cancellationToken = default) =>
        repositorio.ObtenerDetalleAsync(id, cancellationToken);

    public async Task<Resultado<CompraRegistrada>> RegistrarAsync(NuevaCompra datos, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(datos);

        var proveedor = await ObtenerOCrearProveedorAsync(datos.Proveedor, datos.Contacto, cancellationToken);
        if (!proveedor.EsExitoso)
        {
            return Resultado.Fallo<CompraRegistrada>(proveedor.Error!);
        }

        var productos = await repositorio.ObtenerProductosAsync(
            datos.Lineas.Select(l => l.ProductoId).Distinct(), cancellationToken);
        if (datos.Lineas.Any(l => !productos.ContainsKey(l.ProductoId)))
        {
            return Resultado.Fallo<CompraRegistrada>("Uno de los productos de la compra ya no existe.");
        }

        var lineas = datos.Lineas
            .Select(l => new LineaDeCompra(productos[l.ProductoId], l.Cantidad, Money.De(l.CostoUnitario)))
            .ToList();
        var registro = Compra.Registrar(
            proveedor.Valor, datos.Fecha, datos.Nota, Money.De(datos.CargosAdicionales), lineas,
            reloj.GetLocalNow().DateTime);
        if (!registro.EsExitoso)
        {
            return Resultado.Fallo<CompraRegistrada>(registro.Error!);
        }

        var (compra, movimientos) = registro.Valor;
        await repositorio.RegistrarAsync(compra, [.. lineas.Select(l => l.Producto)], movimientos, cancellationToken);
        return Resultado.Exito(new CompraRegistrada(compra.Id, compra.Numero));
    }

    public async Task<Resultado> AnularAsync(Guid id, string? motivo, CancellationToken cancellationToken = default)
    {
        var compra = await repositorio.ObtenerAsync(id, cancellationToken);
        if (compra is null)
        {
            return Resultado.Fallo("La compra no existe.");
        }

        var productos = await repositorio.ObtenerProductosPorPresentacionAsync(
            compra.Lineas.Select(l => l.PresentacionId), cancellationToken);
        var conCambioPosterior = await repositorio.ObtenerPresentacionesConCambioPosteriorAsync(compra, cancellationToken);
        var anulacion = compra.Anular(motivo, productos, conCambioPosterior, reloj.GetLocalNow().DateTime);
        if (!anulacion.EsExitoso)
        {
            return Resultado.Fallo(anulacion.Error!);
        }

        await repositorio.AnularAsync(compra, [.. productos.Values], anulacion.Valor, cancellationToken);
        return Resultado.Exito();
    }

    private async Task<Resultado<Proveedor>> ObtenerOCrearProveedorAsync(
        string? nombre, string? contacto, CancellationToken cancellationToken) =>
        RegistroDeProveedores.ObtenerOCrear(
            await repositorio.BuscarProveedorAsync(TextoDeBusqueda.Normalizar(nombre), cancellationToken), nombre, contacto);
}
