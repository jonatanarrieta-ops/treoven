using Ledger.Application.Seguridad;
using Ledger.Domain.Configuracion;
using Ledger.Domain.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Persistencia.Repositorios;

public sealed class AccesoRepository(IDbContextFactory<LedgerDbContext> fabrica) : IAccesoRepository
{
    public async Task<bool> ExisteAsync(CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Accesos.AnyAsync(cancellationToken);
    }

    public async Task<Acceso?> ObtenerAsync(CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Accesos.AsNoTracking().SingleOrDefaultAsync(cancellationToken);
    }

    public async Task ActualizarAsync(Acceso acceso, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        contexto.Accesos.Update(acceso);
        await contexto.SaveChangesAsync(cancellationToken);
    }

    public async Task CrearPrimerUsoAsync(
        Acceso acceso, ConfiguracionNegocio configuracion, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        contexto.Accesos.Add(acceso);
        contexto.ConfiguracionesNegocio.Add(configuracion);

        // Un solo SaveChanges es una sola transacción: o se guardan los dos o ninguno.
        await contexto.SaveChangesAsync(cancellationToken);
    }
}
