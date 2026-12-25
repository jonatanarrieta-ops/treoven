using Ledger.Application.Respaldos;
using Ledger.Infrastructure.Almacenamiento;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Persistencia;

public sealed class InicializadorBaseDeDatos(
    IDbContextFactory<LedgerDbContext> fabrica,
    RutasDeDatos rutas,
    IAlmacenDeRespaldos? respaldos = null,
    TimeProvider? reloj = null)
{
    public async Task InicializarAsync(CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(rutas.CarpetaRaiz);
        bool yaExistia = File.Exists(rutas.ArchivoBaseDeDatos);

        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);

        if (yaExistia && respaldos is not null
            && (await contexto.Database.GetPendingMigrationsAsync(cancellationToken)).Any()
            && (await contexto.Database.GetAppliedMigrationsAsync(cancellationToken)).Any())
        {
            var ahora = (reloj ?? TimeProvider.System).GetLocalNow().DateTime;
            await respaldos.CrearAsync(
                Path.Combine(respaldos.CarpetaPropia, ServicioDeRespaldos.NombreAntesDeActualizar(ahora)), cancellationToken);
        }

        await contexto.Database.MigrateAsync(cancellationToken);

        await contexto.Database.ExecuteSqlRawAsync("PRAGMA journal_mode = WAL;", cancellationToken);
    }
}
