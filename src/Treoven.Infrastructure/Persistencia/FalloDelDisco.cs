using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Treoven.Infrastructure.Persistencia;

public static class FalloDelDisco
{
    public static bool Es(Exception? ex) =>
        ex is SqliteException sqlite ? ArchivoSqlite.EsProblemaDeDisco(sqlite)
        : ex is DbUpdateException && Es(ex.InnerException);

    // Si falla al confirmar la transacción, EF no la envuelve, y entonces no se distingue de una lectura.
    public static bool EsAlGuardar(Exception ex) => ex is DbUpdateException && Es(ex);
}
