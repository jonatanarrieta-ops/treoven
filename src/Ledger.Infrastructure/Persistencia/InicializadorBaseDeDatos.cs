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

        // Una versión nueva del programa que trae cambios en la base guarda antes una copia de lo que había.
        if (yaExistia && respaldos is not null
            && (await contexto.Database.GetPendingMigrationsAsync(cancellationToken)).Any()
            && (await contexto.Database.GetAppliedMigrationsAsync(cancellationToken)).Any())
        {
            var ahora = (reloj ?? TimeProvider.System).GetLocalNow().DateTime;
            await respaldos.CrearAsync(
                Path.Combine(respaldos.CarpetaPropia, ServicioDeRespaldos.NombreAntesDeActualizar(ahora)), cancellationToken);
        }

        await contexto.Database.MigrateAsync(cancellationToken);

        // WAL: lecturas sin bloquear y mejor rendimiento. Queda guardado en el archivo, basta con fijarlo una vez.
        await contexto.Database.ExecuteSqlRawAsync("PRAGMA journal_mode = WAL;", cancellationToken);
    }
}
