using Treoven.Application.Configuracion;
using Treoven.Domain.Configuracion;
using Microsoft.EntityFrameworkCore;

namespace Treoven.Infrastructure.Persistencia.Repositorios;

public sealed class ConfiguracionNegocioRepository(IDbContextFactory<TreovenDbContext> fabrica)
    : IConfiguracionNegocioRepository
{
    public async Task<ConfiguracionNegocio?> ObtenerAsync(CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.ConfiguracionesNegocio.AsNoTracking().SingleOrDefaultAsync(cancellationToken);
    }

    public async Task ActualizarAsync(ConfiguracionNegocio configuracion, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        contexto.ConfiguracionesNegocio.Update(configuracion);
        await contexto.SaveChangesAsync(cancellationToken);
    }
}
