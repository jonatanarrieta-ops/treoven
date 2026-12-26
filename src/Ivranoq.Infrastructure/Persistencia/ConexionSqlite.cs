using Microsoft.Data.Sqlite;

namespace Ivranoq.Infrastructure.Persistencia;

public static class ConexionSqlite
{
    public static string CadenaPara(string archivo) => new SqliteConnectionStringBuilder
    {
        DataSource = archivo,
        // SQLite trae apagada por defecto la revisión de claves foráneas.
        ForeignKeys = true,
    }.ToString();
}
