using Ledger.Application.Productos;
using Ledger.Domain.Common;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;
using Ledger.Domain.Ventas;

namespace Ledger.Application.Ventas;

// Numero es el que se le muestra a la persona usuaria.
public sealed record VentaRegistrada(Guid Id, int Numero);

public interface IServicioDeVentas
{
    Task<OpcionesDeVenta> ObtenerOpcionesAsync(CancellationToken cancellationToken = default);

    // Dice lo mismo que rechazaría RegistrarAsync, sin guardar nada.
    Task<Resultado> RevisarAsync(NuevaVenta datos, CancellationToken cancellationToken = default);

    Task<Resultado<VentaRegistrada>> RegistrarAsync(NuevaVenta datos, CancellationToken cancellationToken = default);

    Task<Resultado> AnularAsync(Guid id, string? motivo, CancellationToken cancellationToken = default);

    Task<Resultado> CorregirComisionAsync(Guid id, decimal? porcentaje, CancellationToken cancellationToken = default);

    Task<Resultado> EditarAsync(Guid id, DatosDeVentaEditados datos, CancellationToken cancellationToken = default);
}

public sealed class ServicioDeVentas(IVentaRepository repositorio, TimeProvider reloj) : IServicioDeVentas
{
    // La pantalla lo dice igual cuando todavía no hay un canal elegido.
    public const string FaltaElCanal = "Elija el canal de venta.";

    public async Task<OpcionesDeVenta> ObtenerOpcionesAsync(CancellationToken cancellationToken = default) =>
        new(
            await repositorio.ListarCanalesActivosAsync(cancellationToken),
            [.. (await repositorio.ListarMetodosPagoActivosAsync(cancellationToken)).Select(m => new OpcionDeLista(m.Id, m.Nombre))],
            await repositorio.ListarClientesAsync(cancellationToken));

    public async Task<Resultado> RevisarAsync(NuevaVenta datos, CancellationToken cancellationToken = default)
    {
        var preparada = await PrepararAsync(datos, cancellationToken);
        return preparada.EsExitoso ? Resultado.Exito() : Resultado.Fallo(preparada.Error!);
    }

    public async Task<Resultado<VentaRegistrada>> RegistrarAsync(NuevaVenta datos, CancellationToken cancellationToken = default)
    {
        var preparada = await PrepararAsync(datos, cancellationToken);
        if (!preparada.EsExitoso)
        {
            return Resultado.Fallo<VentaRegistrada>(preparada.Error!);
        }

        var (venta, productos, movimientos) = preparada.Valor;
        await repositorio.RegistrarAsync(venta, productos, movimientos, cancellationToken);
        return Resultado.Exito(new VentaRegistrada(venta.Id, venta.Numero));
    }

    public async Task<Resultado> AnularAsync(Guid id, string? motivo, CancellationToken cancellationToken = default)
    {
        var venta = await repositorio.ObtenerAsync(id, cancellationToken);
        if (venta is null)
        {
            return Resultado.Fallo("La venta no existe.");
        }

        var productos = await repositorio.ObtenerProductosPorPresentacionAsync(
            venta.Lineas.Select(l => l.PresentacionId), cancellationToken);
        var anulacion = venta.Anular(motivo, productos, reloj.GetLocalNow().DateTime);
        if (!anulacion.EsExitoso)
        {
            return Resultado.Fallo(anulacion.Error!);
        }

        await repositorio.GuardarCambiosAsync(venta, [.. productos.Values.Distinct()], anulacion.Valor, cancellationToken);
        return Resultado.Exito();
    }

    public async Task<Resultado> CorregirComisionAsync(
        Guid id, decimal? porcentaje, CancellationToken cancellationToken = default)
    {
        if (porcentaje is decimal valor && !Percentage.EstaEnRango(valor))
        {
            return Resultado.Fallo("La comisión debe estar entre 0 % y 100 %.");
        }

        var venta = await repositorio.ObtenerAsync(id, cancellationToken);
        if (venta is null)
        {
            return Resultado.Fallo("La venta no existe.");
        }

        var resultado = venta.CorregirComision(porcentaje is decimal p ? Percentage.De(p) : null);
        if (resultado.EsExitoso)
        {
            await repositorio.GuardarCambiosAsync(venta, [], [], cancellationToken);
        }

        return resultado;
    }

    public async Task<Resultado> EditarAsync(
        Guid id, DatosDeVentaEditados datos, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(datos);

        if ((await repositorio.ListarCanalesActivosAsync(cancellationToken)).All(c => c.Id != datos.CanalVentaId))
        {
            return Resultado.Fallo(FaltaElCanal);
        }

        var forma = await ElegirFormaDePagoAsync(datos.MetodoPagoDeContado, cancellationToken);
        if (!forma.EsExitoso)
        {
            return Resultado.Fallo(forma.Error!);
        }

        var venta = await repositorio.ObtenerAsync(id, cancellationToken);
        if (venta is null)
        {
            return Resultado.Fallo("La venta no existe.");
        }

        var ahora = reloj.GetLocalNow().DateTime;
        var cliente = await ElegirClienteAsync(datos.Cliente, datos.Contacto, datos.BorrarContacto, ahora, cancellationToken);
        if (!cliente.EsExitoso)
        {
            return Resultado.Fallo(cliente.Error!);
        }

        var resultado = venta.CambiarDatos(
            cliente.Valor, datos.CanalVentaId, forma.Valor, datos.FechaAcordada, DateOnly.FromDateTime(ahora));
        if (resultado.EsExitoso)
        {
            await repositorio.GuardarCambiosAsync(venta, [], [], cancellationToken);
        }

        return resultado;
    }

    // La venta armada y revisada, todavía sin guardar.
    private async Task<Resultado<VentaPreparada>> PrepararAsync(NuevaVenta datos, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(datos);
        var ahora = reloj.GetLocalNow().DateTime;

        var opciones = await ValidarOpcionesAsync(datos, cancellationToken);
        if (!opciones.EsExitoso)
        {
            return Resultado.Fallo<VentaPreparada>(opciones.Error!);
        }

        var forma = await ElegirFormaDePagoAsync(datos.MetodoPagoId, cancellationToken);
        if (!forma.EsExitoso)
        {
            return Resultado.Fallo<VentaPreparada>(forma.Error!);
        }

        var cliente = await ElegirClienteAsync(datos.Cliente, datos.Contacto, borrarContacto: false, ahora, cancellationToken);
        if (!cliente.EsExitoso)
        {
            return Resultado.Fallo<VentaPreparada>(cliente.Error!);
        }

        var productos = await repositorio.ObtenerProductosAsync(
            datos.Lineas.Select(l => l.ProductoId).Distinct(), cancellationToken);
        if (datos.Lineas.Any(l => !productos.ContainsKey(l.ProductoId)))
        {
            return Resultado.Fallo<VentaPreparada>("Uno de los productos de la venta ya no existe.");
        }

        var registro = Venta.Registrar(ParaElDominio(datos, forma.Valor, cliente.Valor, productos), ahora);
        if (!registro.EsExitoso)
        {
            return Resultado.Fallo<VentaPreparada>(registro.Error!);
        }

        return Resultado.Exito(new VentaPreparada(registro.Valor.Venta, [.. productos.Values], registro.Valor.Movimientos));
    }

    private async Task<Resultado> ValidarOpcionesAsync(NuevaVenta datos, CancellationToken cancellationToken)
    {
        if (datos.PorcentajeComision is decimal porcentaje && !Percentage.EstaEnRango(porcentaje))
        {
            return Resultado.Fallo("La comisión debe estar entre 0 % y 100 %.");
        }

        var canales = await repositorio.ListarCanalesActivosAsync(cancellationToken);
        return canales.All(c => c.Id != datos.CanalVentaId) ? Resultado.Fallo(FaltaElCanal) : Resultado.Exito();
    }

    // Nula si no se eligió método: el dominio decide si hacía falta.
    private async Task<Resultado<FormaDePago?>> ElegirFormaDePagoAsync(Guid? metodoPagoId, CancellationToken cancellationToken)
    {
        if (metodoPagoId is not Guid id)
        {
            return Resultado.Exito<FormaDePago?>(null);
        }

        var forma = await repositorio.BuscarFormaDePagoAsync(id, cancellationToken);
        return forma.EsExitoso ? Resultado.Exito<FormaDePago?>(forma.Valor) : Resultado.Fallo<FormaDePago?>(forma.Error!);
    }

    private static DatosDeVenta ParaElDominio(
        NuevaVenta datos, FormaDePago? forma, Cliente? cliente, IReadOnlyDictionary<Guid, Producto> productos) => new(
        cliente,
        datos.CanalVentaId,
        datos.EsCredito ? CondicionDePago.Credito : CondicionDePago.Contado,
        datos.PorcentajeComision is decimal p ? Percentage.De(p) : null,
        forma,
        Money.De(datos.AbonoInicial),
        [.. datos.Lineas.Select(l => new LineaDeVenta(productos[l.ProductoId], l.Cantidad, Money.De(l.PrecioUnitario)))],
        datos.FechaAcordada);

    // Nulo si no se escribió ninguno. "laura", "Laura" y "LAURA " son el mismo cliente. Si ya existe y se escribe un
    // contacto, se actualiza; vacío no cambia nada, salvo que se pida borrarlo.
    private async Task<Resultado<Cliente?>> ElegirClienteAsync(
        string? nombre, string? contacto, bool borrarContacto, DateTime ahora, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(nombre))
        {
            return Resultado.Exito<Cliente?>(null);
        }

        var existente = await repositorio.BuscarClienteAsync(TextoDeBusqueda.Normalizar(nombre), cancellationToken);
        if (existente is null)
        {
            var nuevo = Cliente.Crear(nombre, contacto, ahora);
            return nuevo.EsExitoso ? Resultado.Exito<Cliente?>(nuevo.Valor) : Resultado.Fallo<Cliente?>(nuevo.Error!);
        }

        if (borrarContacto || !string.IsNullOrWhiteSpace(contacto))
        {
            var actualizacion = existente.Actualizar(existente.Nombre, contacto);
            if (!actualizacion.EsExitoso)
            {
                return Resultado.Fallo<Cliente?>(actualizacion.Error!);
            }
        }

        return Resultado.Exito<Cliente?>(existente);
    }

    private sealed record VentaPreparada(
        Venta Venta, IReadOnlyCollection<Producto> Productos, IReadOnlyList<MovimientoInventario> Movimientos);
}
