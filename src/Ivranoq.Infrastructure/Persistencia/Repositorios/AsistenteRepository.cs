using Ivranoq.Application.Configuracion;
using Ivranoq.Domain.Configuracion;
using Microsoft.EntityFrameworkCore;

namespace Ivranoq.Infrastructure.Persistencia.Repositorios;

public sealed class AsistenteRepository(IDbContextFactory<IvranoqDbContext> fabrica) : IAsistenteRepository
{
    public async Task TerminarAsync(
        ConfiguracionNegocio configuracion, IReadOnlyList<Categoria> nuevas, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        contexto.Categorias.AddRange(nuevas);
        contexto.ConfiguracionesNegocio.Update(configuracion);

        // Un solo SaveChanges es una sola transacción. Si una categoría falla, el asistente sigue sin completar.
        await contexto.SaveChangesAsync(cancellationToken);
    }
}
