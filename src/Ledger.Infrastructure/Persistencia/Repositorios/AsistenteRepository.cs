using Ledger.Application.Configuracion;
using Ledger.Domain.Configuracion;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Persistencia.Repositorios;

public sealed class AsistenteRepository(IDbContextFactory<LedgerDbContext> fabrica) : IAsistenteRepository
{
    public async Task TerminarAsync(
        ConfiguracionNegocio configuracion, IReadOnlyList<Categoria> nuevas, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        contexto.Categorias.AddRange(nuevas);
        contexto.ConfiguracionesNegocio.Update(configuracion);

        // Un solo SaveChanges es una sola transacción: si una categoría falla, el asistente sigue sin completar.
        await contexto.SaveChangesAsync(cancellationToken);
    }
}
