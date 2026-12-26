using Ivranoq.Application.Seguridad;
using Ivranoq.Domain.Configuracion;
using Ivranoq.Domain.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace Ivranoq.Infrastructure.Persistencia.Repositorios;

public sealed class AccesoRepository(IDbContextFactory<IvranoqDbContext> fabrica) : IAccesoRepository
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

        await contexto.SaveChangesAsync(cancellationToken);
    }
}
