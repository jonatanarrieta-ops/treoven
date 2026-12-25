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
    private const string DatosDeUnaVersionMasNueva =
        "Estos datos son de una versión más nueva de Ledger. Instale la versión más reciente.";

    public async Task InicializarAsync(CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(rutas.CarpetaRaiz);
        bool yaExistia = File.Exists(rutas.ArchivoBaseDeDatos);

        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);

        var conocidas = contexto.Database.GetMigrations().ToList();
        var aplicadas = (await contexto.Database.GetAppliedMigrationsAsync(cancellationToken)).ToList();
        if (aplicadas.Except(conocidas).Any())
        {
            throw new DatosQueNoSeAbrenException(DatosDeUnaVersionMasNueva);
        }

        // EF Core anota aquí que está migrando y espera sin límite a que se borre. Si se fue la luz en ese momento, nadie la
        // borra. InstanciaUnica garantiza que ningún otro Ledger está migrando esta base.
        await contexto.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS \"__EFMigrationsLock\";", cancellationToken);

        if (yaExistia && respaldos is not null && aplicadas.Count > 0 && conocidas.Except(aplicadas).Any())
        {
            var ahora = (reloj ?? TimeProvider.System).GetLocalNow().DateTime;
            await respaldos.CrearAsync(
                Path.Combine(respaldos.CarpetaPropia, ServicioDeRespaldos.NombreAntesDeActualizar(ahora)), cancellationToken);
        }

        await contexto.Database.MigrateAsync(cancellationToken);

        await contexto.Database.ExecuteSqlRawAsync("PRAGMA journal_mode = WAL;", cancellationToken);
    }
}
