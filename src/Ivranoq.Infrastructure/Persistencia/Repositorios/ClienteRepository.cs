using Ivranoq.Application.Ventas;
using Ivranoq.Domain.Ventas;
using Microsoft.EntityFrameworkCore;

namespace Ivranoq.Infrastructure.Persistencia.Repositorios;

public sealed class ClienteRepository(IDbContextFactory<IvranoqDbContext> fabrica) : IClienteRepository
{
    public async Task<Cliente?> ObtenerAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Clientes.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<bool> ExisteNombreAsync(string nombreBusqueda, Guid? exceptoId, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Clientes.AnyAsync(
            c => c.NombreBusqueda == nombreBusqueda && c.Id != exceptoId, cancellationToken);
    }

    public async Task<bool> TieneVentasAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Ventas.AnyAsync(v => v.ClienteId == id, cancellationToken);
    }

    public async Task AgregarAsync(Cliente cliente, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        contexto.Clientes.Add(cliente);
        await contexto.SaveChangesAsync(cancellationToken);
    }

    public async Task ActualizarAsync(Cliente cliente, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        contexto.Clientes.Update(cliente);
        await contexto.SaveChangesAsync(cancellationToken);
    }

    public async Task EliminarAsync(Cliente cliente, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        contexto.Clientes.Remove(cliente);
        await contexto.SaveChangesAsync(cancellationToken);
    }
}
