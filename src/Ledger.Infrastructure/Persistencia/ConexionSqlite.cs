using Microsoft.Data.Sqlite;

namespace Ledger.Infrastructure.Persistencia;

public static class ConexionSqlite
{
    public static string CadenaPara(string archivo) => new SqliteConnectionStringBuilder
    {
        DataSource = archivo,
        // Integridad referencial: en SQLite viene apagada por defecto.
        ForeignKeys = true,
    }.ToString();
}
