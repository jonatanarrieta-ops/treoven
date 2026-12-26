using Ivranoq.Application.Respaldos;
using Ivranoq.Infrastructure.Almacenamiento;
using Ivranoq.Infrastructure.Respaldos;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Ivranoq.Infrastructure.Persistencia;

public sealed class InicializadorBaseDeDatos(
    IDbContextFactory<IvranoqDbContext> fabrica,
    RutasDeDatos rutas,
    CambioDeDatos cambio,
    IAlmacenDeRespaldos respaldos,
    TimeProvider reloj)
{
    private const string DatosDeUnaVersionMasNueva =
        "Estos datos son de una versión más nueva de Ivranoq. Instale la versión más reciente.";

    private const string FotosSinDevolver =
        "La última restauración de un respaldo quedó a medias, y otro programa no deja devolver las fotos a su sitio. " +
        "Sus datos no se han perdido.\n\nReinicie el computador y vuelva a abrir Ivranoq. Si sigue igual, pida ayuda técnica.";

    public async Task InicializarAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await PrepararAsync(cancellationToken);
        }
        catch (SqliteException ex) when (ArchivoSqlite.EsProblemaDeDisco(ex))
        {
            throw new IOException(ex.Message, ex);
        }
    }

    private async Task PrepararAsync(CancellationToken cancellationToken)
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

        RecuperarRestauracion();

        // EF Core anota aquí que está migrando y espera sin límite a que se borre. Si se fue la luz en ese momento, nadie la
        // borra. InstanciaUnica impide que otro Ivranoq de esta sesión de Windows esté migrando la misma base.
        await contexto.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS \"__EFMigrationsLock\";", cancellationToken);

        // Aunque no haya nada que aplicar, MigrateAsync arma y compara el modelo entero, y eso demora la apertura.
        if (conocidas.Except(aplicadas).Any())
        {
            if (yaExistia && aplicadas.Count > 0)
            {
                var ahora = reloj.GetLocalNow().DateTime;
                await respaldos.CrearAsync(
                    Path.Combine(respaldos.CarpetaPropia, ServicioDeRespaldos.NombreAntesDeActualizar(ahora)), cancellationToken);
            }

            await contexto.Database.MigrateAsync(cancellationToken);
        }

        await contexto.Database.ExecuteSqlRawAsync("PRAGMA journal_mode = WAL;", cancellationToken);
    }

    private void RecuperarRestauracion()
    {
        try
        {
            cambio.Recuperar();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new DatosQueNoSeAbrenException(FotosSinDevolver, ex);
        }
    }
}
