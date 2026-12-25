using Microsoft.Data.Sqlite;

namespace Ledger.Infrastructure.Persistencia;

public static class ConexionSqlite
{
    public static string CadenaPara(string archivo) => new SqliteConnectionStringBuilder
    {
        DataSource = archivo,
        // En SQLite viene apagada por defecto.
        ForeignKeys = true,
    }.ToString();
}
