using System.IO.Compression;
using Ledger.Application.Respaldos;
using Ledger.Domain.Common;
using Ledger.Infrastructure.Almacenamiento;
using Ledger.Infrastructure.Persistencia;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ledger.Infrastructure.Respaldos;

// La API de respaldo de SQLite da una copia consistente aunque el programa esté abierto.
public sealed partial class AlmacenDeRespaldos(
    RutasDeDatos rutas,
    IDbContextFactory<LedgerDbContext> fabrica,
    ILogger<AlmacenDeRespaldos> logger,
    string? carpetaTemporal = null) : IAlmacenDeRespaldos
{
    private readonly string _carpetaTemporal = carpetaTemporal ?? Path.GetTempPath();

    private const string EntradaBase = "ledger.db";
    private const string PrefijoImagenes = "imagenes/";
    private const string NoEsRespaldo = "Ese archivo no es un respaldo de Ledger o está dañado.";

    public string CarpetaPropia => rutas.CarpetaRespaldos;

    public async Task CrearAsync(string archivoZip, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(archivoZip)!);
        string temporal = NuevoTemporal();
        string zipTemporal = archivoZip + ".tmp";
        try
        {
            await Task.Run(
                () =>
                {
                    CopiarBase(rutas.ArchivoBaseDeDatos, temporal);
                    EscribirZip(temporal, zipTemporal, cancellationToken);
                    File.Move(zipTemporal, archivoZip, overwrite: true);
                },
                cancellationToken);
        }
        finally
        {
            BorrarBaseTemporal(temporal);
            BorrarSiExiste(zipTemporal);
        }
    }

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
            if (!ExtraerBase(archivoZip, temporal) || !await EstaIntegraAsync(temporal, cancellationToken))
            {
                return Resultado.Fallo(NoEsRespaldo);
            }

            var migraciones = await LeerMigracionesAsync(temporal, cancellationToken);
            if (migraciones is null)
            {
                return Resultado.Fallo(NoEsRespaldo);
            }

            await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
            var conocidas = contexto.Database.GetMigrations().ToHashSet(StringComparer.Ordinal);
            return migraciones.All(conocidas.Contains)
                ? Resultado.Exito()
                : Resultado.Fallo("Ese respaldo es de una versión más nueva de Ledger. Actualice el programa antes de restaurarlo.");
        }
        catch (Exception ex) when (ex is InvalidDataException or SqliteException or IOException)
        {
            return Resultado.Fallo(NoEsRespaldo);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            BorrarBaseTemporal(temporal);
        }
    }

    public async Task RestaurarAsync(string archivoZip, CancellationToken cancellationToken)
    {
        string temporal = NuevoTemporal();
        string carpetaImagenes = Path.GetDirectoryName(rutas.CarpetaImagenesProductos)!;
        string imagenesNuevas = carpetaImagenes + ".restaurando";
        try
        {
            if (!ExtraerBase(archivoZip, temporal))
            {
                throw new InvalidDataException(NoEsRespaldo);
            }

            await Task.Run(
                () =>
                {
                    ExtraerImagenes(archivoZip, imagenesNuevas);
                    ReemplazarImagenesYBase(carpetaImagenes, imagenesNuevas, temporal);
                    BorrarRecibos();
                },
                cancellationToken);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            BorrarBaseTemporal(temporal);
            BorrarCarpetaSiExiste(imagenesNuevas);
        }
    }

    private void EscribirZip(string copiaDeLaBase, string destino, CancellationToken cancellationToken)
    {
        using var zip = ZipFile.Open(destino, ZipArchiveMode.Create);
        zip.CreateEntryFromFile(copiaDeLaBase, EntradaBase, CompressionLevel.Optimal);
        string carpetaImagenes = Path.GetDirectoryName(rutas.CarpetaImagenesProductos)!;
        if (!Directory.Exists(carpetaImagenes))
        {
            return;
        }

        foreach (string archivo in Directory.EnumerateFiles(carpetaImagenes, "*", SearchOption.AllDirectories))
        {
            cancellationToken.ThrowIfCancellationRequested();
            string relativa = Path.GetRelativePath(carpetaImagenes, archivo).Replace('\\', '/');
            zip.CreateEntryFromFile(archivo, PrefijoImagenes + relativa, CompressionLevel.NoCompression);
        }
    }

    private void ReemplazarImagenesYBase(string carpetaImagenes, string imagenesNuevas, string baseNueva)
    {
        string imagenesViejas = carpetaImagenes + ".anteriores";

        // Las fotos van primero porque, si alguna está en uso, falla aquí, antes de tocar la base.
        BorrarCarpetaSiExiste(imagenesViejas);
        bool habiaImagenes = Directory.Exists(carpetaImagenes);
        if (habiaImagenes)
        {
            Directory.Move(carpetaImagenes, imagenesViejas);
        }

        Directory.Move(imagenesNuevas, carpetaImagenes);
        try
        {
            SqliteConnection.ClearAllPools();
            CopiarBase(baseNueva, rutas.ArchivoBaseDeDatos);
        }
        catch
        {
            Directory.Delete(carpetaImagenes, recursive: true);
            if (habiaImagenes)
            {
                Directory.Move(imagenesViejas, carpetaImagenes);
            }

            throw;
        }

        BorrarCarpetaSiExiste(imagenesViejas);
    }

    // Podrían no coincidir con la base restaurada, y cada uno se vuelve a crear desde su venta (ADR-0014).
    private void BorrarRecibos()
    {
        if (!Directory.Exists(rutas.CarpetaRecibos))
        {
            return;
        }

        foreach (string recibo in Directory.EnumerateFiles(rutas.CarpetaRecibos, "*.pdf", new EnumerationOptions()))
        {
            try
            {
                File.Delete(recibo);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // La base ya quedó restaurada, y un recibo abierto en otro programa no debe deshacer eso.
                LogReciboSinBorrar(logger, ex, recibo);
            }
        }
    }

    private string NuevoTemporal() => Path.Combine(_carpetaTemporal, $"ledger-{Guid.NewGuid():N}.db");

    public void Eliminar(string archivoZip) => BorrarSiExiste(archivoZip);

    private static void CopiarBase(string origen, string destino)
    {
        using var conexionOrigen = new SqliteConnection(SinCache(origen));
        using var conexionDestino = new SqliteConnection(SinCache(destino));
        AbrirConEspera(conexionOrigen);
        AbrirConEspera(conexionDestino);
        conexionOrigen.BackupDatabase(conexionDestino);
    }

    // BackupDatabase no reintenta como los demás comandos, y falla si encuentra la base ocupada un instante.
    private static void AbrirConEspera(SqliteConnection conexion)
    {
        conexion.Open();
        using var comando = conexion.CreateCommand();
        comando.CommandText = "PRAGMA busy_timeout = 5000";
        comando.ExecuteNonQuery();
    }

    // Sin caché de conexiones, para que el archivo quede libre apenas se termina.
    private static string SinCache(string archivo) =>
        new SqliteConnectionStringBuilder(ConexionSqlite.CadenaPara(archivo)) { Pooling = false }.ToString();

    private static bool ExtraerBase(string archivoZip, string destino)
    {
        using var zip = ZipFile.OpenRead(archivoZip);
        var entrada = zip.GetEntry(EntradaBase);
        if (entrada is null)
        {
            return false;
        }

        entrada.ExtractToFile(destino, overwrite: true);
        return true;
    }

    private static void ExtraerImagenes(string archivoZip, string destino)
    {
        BorrarCarpetaSiExiste(destino);
        Directory.CreateDirectory(destino);
        string raiz = Path.GetFullPath(destino) + Path.DirectorySeparatorChar;
        using var zip = ZipFile.OpenRead(archivoZip);
        foreach (var entrada in zip.Entries.Where(e => e.FullName.StartsWith(PrefijoImagenes, StringComparison.Ordinal) && e.Name.Length > 0))
        {
            string ruta = Path.GetFullPath(Path.Combine(destino, entrada.FullName[PrefijoImagenes.Length..]));

            // Una entrada con "..\" no debe escribir fuera de la carpeta de imágenes.
            if (!ruta.StartsWith(raiz, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(NoEsRespaldo);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
            entrada.ExtractToFile(ruta, overwrite: true);
        }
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

    // Al abrir una base en modo WAL, SQLite deja al lado los archivos -wal y -shm, que hay que borrar con ella.
    private static void BorrarBaseTemporal(string archivo)
    {
        foreach (string sufijo in (string[])["", "-wal", "-shm", "-journal"])
        {
            BorrarSiExiste(archivo + sufijo);
        }
    }

    private static void BorrarSiExiste(string archivo)
    {
        if (File.Exists(archivo))
        {
            File.Delete(archivo);
        }
    }

    private static void BorrarCarpetaSiExiste(string carpeta)
    {
        if (Directory.Exists(carpeta))
        {
            Directory.Delete(carpeta, recursive: true);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "No se pudo borrar el recibo {Ruta} al restaurar")]
    private static partial void LogReciboSinBorrar(ILogger logger, Exception excepcion, string ruta);
}
