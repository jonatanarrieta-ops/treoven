using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Treoven.Application.Respaldos;
using Treoven.Domain.Common;
using Treoven.Infrastructure.Almacenamiento;
using Treoven.Infrastructure.Persistencia;

namespace Treoven.Infrastructure.Respaldos;

// La API de respaldo de SQLite da una copia consistente aunque el programa esté abierto.
public sealed partial class AlmacenDeRespaldos(
    RutasDeDatos rutas,
    IDbContextFactory<TreovenDbContext> fabrica,
    CambioDeDatos cambio,
    ILogger<AlmacenDeRespaldos> logger,
    string? carpetaTemporal = null) : IAlmacenDeRespaldos
{
    private const string ExtensionTemporal = ".tmp";

    // Un corte puede dejar temporales con una copia completa de los datos. Los recientes podrían ser de otro Ivranoq abierto.
    private static readonly TimeSpan EdadDeUnTemporalOlvidado = TimeSpan.FromDays(1);

    private readonly string _carpetaTemporal = carpetaTemporal ?? Path.GetTempPath();

    // El respaldo automático corre en segundo plano: a mitad de una restauración guardaría la base de un día con las fotos de otro.
    private readonly Lock _turno = new();

    private string CarpetaImagenes => Path.GetDirectoryName(rutas.CarpetaImagenesProductos)!;

    public string CarpetaPropia => rutas.CarpetaRespaldos;

    public Task<string> CrearAsync(string archivoZip, CancellationToken cancellationToken) =>
        EnTurnoAsync(() => Crear(archivoZip, cancellationToken), cancellationToken);

    public Task<IReadOnlyList<ArchivoDeRespaldo>> ListarAsync(string carpeta, CancellationToken cancellationToken)
    {
        IReadOnlyList<ArchivoDeRespaldo> lista = Directory.Exists(carpeta)
            ? [.. new DirectoryInfo(carpeta).EnumerateFiles("*.zip").Select(f => new ArchivoDeRespaldo(f.FullName, f.LastWriteTime, f.Length))]
            : [];
        return Task.FromResult(lista);
    }

    public async Task<Resultado> ValidarAsync(string archivoZip, CancellationToken cancellationToken)
    {
        string temporal = NuevoTemporal();
        try
        {
            // SQLite no es asíncrono de verdad: sin Task.Run, revisar una base grande congela la ventana.
            return await Task.Run(() => ValidarExtrayendoAsync(archivoZip, temporal, cancellationToken), cancellationToken);
        }
        catch (Exception ex) when (ex is InvalidDataException or EndOfStreamException)
        {
            return Resultado.Fallo(ContenidoDelRespaldo.NoEsRespaldo);
        }
        catch (SqliteException ex)
        {
            return ArchivoSqlite.EsProblemaDeDisco(ex)
                ? throw new IOException(ex.Message, ex)
                : Resultado.Fallo(ContenidoDelRespaldo.NoEsRespaldo);
        }
        finally
        {
            BorrarBaseTemporal(temporal);
        }
    }

    public Task RestaurarAsync(string archivoZip, CancellationToken cancellationToken) =>
        EnTurnoAsync(() => Restaurar(archivoZip), cancellationToken);

    public void Eliminar(string archivoZip) => BorrarSiSePuede(archivoZip);

    private Task<T> EnTurnoAsync<T>(Func<T> trabajo, CancellationToken cancellationToken) =>
        Task.Run(
            () =>
            {
                lock (_turno)
                {
                    try
                    {
                        return trabajo();
                    }
                    catch (SqliteException ex)
                    {
                        throw ArchivoSqlite.EsProblemaDeDisco(ex)
                            ? new IOException(ex.Message, ex)
                            : new InvalidDataException(ex.Message, ex);
                    }
                }
            },
            cancellationToken);

    private string Crear(string archivoZip, CancellationToken cancellationToken)
    {
        string carpeta = Path.GetDirectoryName(archivoZip)!;
        Directory.CreateDirectory(carpeta);
        BorrarTemporalesOlvidados(carpeta);
        string temporal = NuevoTemporal();
        string zipTemporal = archivoZip + ExtensionTemporal;
        try
        {
            ArchivoSqlite.Copiar(rutas.ArchivoBaseDeDatos, temporal);
            ContenidoDelRespaldo.Escribir(temporal, CarpetaImagenes, zipTemporal, cancellationToken);
            string destino = NombreLibre(archivoZip);
            File.Move(zipTemporal, destino);
            return destino;
        }
        finally
        {
            BorrarBaseTemporal(temporal);
            BorrarSiSePuede(zipTemporal);
        }
    }

    // Deshacer una restauración en el mismo minuto escribiría lo que se quiere cambiar sobre la única copia de lo bueno.
    private static string NombreLibre(string archivoZip)
    {
        string sinExtension = Path.ChangeExtension(archivoZip, null);
        string libre = archivoZip;
        for (int numero = 2; File.Exists(libre); numero++)
        {
            libre = $"{sinExtension}-{numero}{Path.GetExtension(archivoZip)}";
        }

        return libre;
    }

    private bool Restaurar(string archivoZip)
    {
        string temporal = NuevoTemporal();
        try
        {
            cambio.Recuperar();
            var fecha = ContenidoDelRespaldo.ExtraerBase(archivoZip, temporal);
            ContenidoDelRespaldo.ExtraerImagenes(archivoZip, cambio.CarpetaDeImagenesNuevas);

            // La fecha se anota antes, para que quede aunque se vaya la luz a mitad del cambio.
            LogRestaurando(logger, fecha);
            cambio.Reemplazar(temporal);
            LogRestaurado(logger);
            return true;
        }
        catch (Exception ex)
        {
            LogSinRestaurar(logger, ex);
            throw;
        }
        finally
        {
            BorrarBaseTemporal(temporal);
            cambio.BorrarSobrantes();
        }
    }

    private async Task<Resultado> ValidarExtrayendoAsync(string archivoZip, string temporal, CancellationToken cancellationToken)
    {
        ContenidoDelRespaldo.ExtraerBase(archivoZip, temporal);
        if (!await EstaIntegraAsync(temporal, cancellationToken)
            || await LeerMigracionesAsync(temporal, cancellationToken) is not { } migraciones)
        {
            return Resultado.Fallo(ContenidoDelRespaldo.NoEsRespaldo);
        }

        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        var conocidas = contexto.Database.GetMigrations().ToHashSet(StringComparer.Ordinal);
        return migraciones.All(conocidas.Contains)
            ? Resultado.Exito()
            : Resultado.Fallo("Ese respaldo es de una versión más nueva de Ivranoq. Actualice el programa antes de restaurarlo.");
    }

    // Una base dañada se copia tal cual. Sin esta revisión, los respaldos dañados irían reemplazando a los buenos.
    private static async Task<bool> EstaIntegraAsync(string archivo, CancellationToken cancellationToken)
    {
        await using var conexion = await AbrirSoloLecturaAsync(archivo, cancellationToken);
        await using var comando = conexion.CreateCommand();
        comando.CommandText = "PRAGMA integrity_check";
        return await comando.ExecuteScalarAsync(cancellationToken) is "ok";
    }

    private static async Task<IReadOnlyList<string>?> LeerMigracionesAsync(string archivo, CancellationToken cancellationToken)
    {
        await using var conexion = await AbrirSoloLecturaAsync(archivo, cancellationToken);
        await using var comando = conexion.CreateCommand();
        comando.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' AND name = '__EFMigrationsHistory'";
        if (await comando.ExecuteScalarAsync(cancellationToken) is null)
        {
            return null;
        }

        comando.CommandText = "SELECT MigrationId FROM __EFMigrationsHistory";
        var lista = new List<string>();
        await using var lector = await comando.ExecuteReaderAsync(cancellationToken);
        while (await lector.ReadAsync(cancellationToken))
        {
            lista.Add(lector.GetString(0));
        }

        return lista;
    }

    private static async Task<SqliteConnection> AbrirSoloLecturaAsync(string archivo, CancellationToken cancellationToken)
    {
        var conexion = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = archivo,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false,
        }.ToString());
        await conexion.OpenAsync(cancellationToken);
        return conexion;
    }

    private string NuevoTemporal() => Path.Combine(_carpetaTemporal, $"ivranoq-{Guid.NewGuid():N}.db");

    private void BorrarTemporalesOlvidados(string carpetaDelRespaldo)
    {
        var limite = DateTime.UtcNow - EdadDeUnTemporalOlvidado;
        var opciones = new EnumerationOptions { IgnoreInaccessible = true };
        var zips = new DirectoryInfo(carpetaDelRespaldo).EnumerateFiles("*" + ExtensionTemporal, opciones)
            .Where(a => ServicioDeRespaldos.EsNombrePropio(a.Name));

        // La de creación, porque la de modificación puede venir de adentro de un respaldo viejo.
        var bases = new DirectoryInfo(_carpetaTemporal).EnumerateFiles("ivranoq-*.db*", opciones)
            .Where(a => NombreDeTemporal().IsMatch(a.Name) && a.CreationTimeUtc < limite);
        foreach (var olvidado in zips.Concat(bases).ToList())
        {
            BorrarSiSePuede(olvidado.FullName);
        }
    }

    private void BorrarBaseTemporal(string archivo)
    {
        foreach (string sufijo in ArchivoSqlite.Sufijos)
        {
            BorrarSiSePuede(archivo + sufijo);
        }
    }

    // Un archivo viejo que no se deja borrar no debe tapar el resultado de lo que ya se hizo.
    private void BorrarSiSePuede(string archivo)
    {
        try
        {
            File.Delete(archivo);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LogSinBorrar(logger, ex, archivo);
        }
    }

    [GeneratedRegex(@"^ivranoq-[0-9a-f]{32}\.db(-wal|-shm|-journal)?$")]
    private static partial Regex NombreDeTemporal();

    [LoggerMessage(Level = LogLevel.Warning, Message = "No se pudo borrar {Ruta}")]
    private static partial void LogSinBorrar(ILogger logger, Exception excepcion, string ruta);

    [LoggerMessage(Level = LogLevel.Information, Message = "Restaurando el respaldo del {Fecha:yyyy-MM-dd HH:mm}")]
    private static partial void LogRestaurando(ILogger logger, DateTimeOffset fecha);

    [LoggerMessage(Level = LogLevel.Information, Message = "Respaldo restaurado")]
    private static partial void LogRestaurado(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "No se pudo restaurar el respaldo")]
    private static partial void LogSinRestaurar(ILogger logger, Exception excepcion);
}
