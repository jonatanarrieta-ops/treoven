using Ledger.Domain.Common;
using Ledger.Domain.Ventas;

namespace Ledger.Application.Ventas;

public sealed record FiltroClientes(string? Texto = null, bool SoloQueDeben = false);

// TotalDeLoQueDebe es el total de las ventas que aún tienen saldo; FechaAcordada, la más próxima de ellas.
public sealed record DeudaDeCliente(
    decimal Saldo, decimal TotalDeLoQueDebe, int DiasSinAbonar, DateTime? UltimoAbono, DateOnly? FechaAcordada)
{
    // Hacia abajo: mientras deba algo nunca llega a 100.
    public int PorcentajePagado => (int)Math.Floor((TotalDeLoQueDebe - Saldo) * 100 / TotalDeLoQueDebe);

    public bool Vencida => Cartera.EstaVencida(DiasSinAbonar);
}

// Deuda nula = no debe.
public sealed record ClienteConSaldo(
    Guid Id,
    string Nombre,
    string? Contacto,
    DateTime ClienteDesde,
    int Compras,
    decimal TotalComprado,
    DateTime? UltimaCompra,
    DeudaDeCliente? Deuda);

public sealed record ResultadoDeClientes(
    IReadOnlyList<ClienteConSaldo> Clientes, decimal PorCobrar, int ClientesQueDeben, int ClientesVencidos);

public interface IConsultaDeClientes
{
    // Las ventas anuladas no cuentan ni en lo comprado ni en lo que se debe.
    Task<ResultadoDeClientes> BuscarAsync(FiltroClientes filtro, DateOnly hoy, CancellationToken cancellationToken);
}

public interface IClienteRepository
{
    Task<Cliente?> ObtenerAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> ExisteNombreAsync(string nombreBusqueda, Guid? exceptoId, CancellationToken cancellationToken);

    Task<bool> TieneVentasAsync(Guid id, CancellationToken cancellationToken);

    Task AgregarAsync(Cliente cliente, CancellationToken cancellationToken);

    Task ActualizarAsync(Cliente cliente, CancellationToken cancellationToken);

    Task EliminarAsync(Cliente cliente, CancellationToken cancellationToken);
}

public interface IServicioDeClientes
{
    Task<ResultadoDeClientes> BuscarAsync(FiltroClientes filtro, CancellationToken cancellationToken = default);

    Task<Resultado<Guid>> CrearAsync(string? nombre, string? contacto, CancellationToken cancellationToken = default);

    Task<Resultado> EditarAsync(Guid id, string? nombre, string? contacto, CancellationToken cancellationToken = default);

    Task<Resultado> EliminarAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed class ServicioDeClientes(
    IConsultaDeClientes consulta, IClienteRepository repositorio, TimeProvider reloj) : IServicioDeClientes
{
    public Task<ResultadoDeClientes> BuscarAsync(FiltroClientes filtro, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filtro);
        return consulta.BuscarAsync(filtro, DateOnly.FromDateTime(reloj.GetLocalNow().DateTime), cancellationToken);
    }

    public async Task<Resultado<Guid>> CrearAsync(string? nombre, string? contacto, CancellationToken cancellationToken = default)
    {
        var creado = Cliente.Crear(nombre, contacto, reloj.GetLocalNow().DateTime);
        if (!creado.EsExitoso)
        {
            return Resultado.Fallo<Guid>(creado.Error!);
        }

        var cliente = creado.Valor;
        if (await repositorio.ExisteNombreAsync(cliente.NombreBusqueda, null, cancellationToken))
        {
            return Resultado.Fallo<Guid>(NombreRepetido(cliente.Nombre));
        }

        await repositorio.AgregarAsync(cliente, cancellationToken);
        return Resultado.Exito(cliente.Id);
    }

    public async Task<Resultado> EditarAsync(Guid id, string? nombre, string? contacto, CancellationToken cancellationToken = default)
    {
        var cliente = await repositorio.ObtenerAsync(id, cancellationToken);
        if (cliente is null)
        {
            return Resultado.Fallo("El cliente no existe.");
        }

        var actualizacion = cliente.Actualizar(nombre, contacto);
        if (!actualizacion.EsExitoso)
        {
            return actualizacion;
        }

        if (await repositorio.ExisteNombreAsync(cliente.NombreBusqueda, id, cancellationToken))
        {
            return Resultado.Fallo(NombreRepetido(cliente.Nombre));
        }

        await repositorio.ActualizarAsync(cliente, cancellationToken);
        return Resultado.Exito();
    }

    // Solo se borra un cliente sin ventas (por ejemplo, uno creado por error); el historial nunca se pierde.
    public async Task<Resultado> EliminarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var cliente = await repositorio.ObtenerAsync(id, cancellationToken);
        if (cliente is null)
        {
            return Resultado.Fallo("El cliente no existe.");
        }

        if (await repositorio.TieneVentasAsync(id, cancellationToken))
        {
            return Resultado.Fallo("Este cliente tiene ventas registradas y no se puede eliminar.");
        }

        await repositorio.EliminarAsync(cliente, cancellationToken);
        return Resultado.Exito();
    }

    private static string NombreRepetido(string nombre) =>
        $"Ya existe un cliente llamado \"{nombre}\". Agregue el apellido o una seña para distinguirlos.";
}
