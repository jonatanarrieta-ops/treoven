using Microsoft.Data.Sqlite;

namespace Treoven.Infrastructure.Persistencia;

// Operaciones sobre el archivo de una base, sin caché de conexiones para que quede libre apenas se termina.
internal static class ArchivoSqlite
{
    // Al abrir una base en modo WAL, SQLite deja al lado los archivos -wal y -shm, que hay que borrar con ella.
    public static readonly IReadOnlyList<string> Sufijos = ["", "-wal", "-shm", "-journal"];

    private const int SinPermiso = 3;
    private const int Ocupada = 5;
    private const int Bloqueada = 6;
    private const int SoloLectura = 8;
    private const int ErrorDeLectura = 10;
    private const int DiscoLleno = 13;
    private const int NoSePuedeAbrir = 14;

    // Lo demás (archivo que no es una base, páginas dañadas) sí es culpa del contenido.
    public static bool EsProblemaDeDisco(SqliteException ex) =>
        ex.SqliteErrorCode is SinPermiso or Ocupada or Bloqueada or SoloLectura or ErrorDeLectura or DiscoLleno or NoSePuedeAbrir;

    public static void Copiar(string origen, string destino)
    {
        using var conexionOrigen = Abrir(origen);
        using var conexionDestino = Abrir(destino);
        conexionOrigen.BackupDatabase(conexionDestino);
    }

    public static long LeerNumeroDeUsuario(string archivo)
    {
        using var conexion = Abrir(archivo);
        using var comando = conexion.CreateCommand();
        comando.CommandText = "PRAGMA user_version";
        return (long)comando.ExecuteScalar()!;
    }

    public static void EscribirNumeroDeUsuario(string archivo, int numero)
    {
        using var conexion = Abrir(archivo);
        using var comando = conexion.CreateCommand();
        comando.CommandText = $"PRAGMA user_version = {numero}";
        comando.ExecuteNonQuery();
    }

    // BackupDatabase no reintenta como los demás comandos, y falla si encuentra la base ocupada un instante.
    private static SqliteConnection Abrir(string archivo)
    {
        var conexion = new SqliteConnection(
            new SqliteConnectionStringBuilder(ConexionSqlite.CadenaPara(archivo)) { Pooling = false }.ToString());
        try
        {
            conexion.Open();
            using var comando = conexion.CreateCommand();
            comando.CommandText = "PRAGMA busy_timeout = 5000";
            comando.ExecuteNonQuery();
            return conexion;
        }
        catch
        {
            conexion.Dispose();
            throw;
        }
    }
}
