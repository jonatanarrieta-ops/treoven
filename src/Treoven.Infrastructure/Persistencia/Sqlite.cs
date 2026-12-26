namespace Treoven.Infrastructure.Persistencia;

public static class Sqlite
{
    // NOCASE solo ignora mayúsculas de letras ASCII. Para buscar sin tildes se usa TextoDeBusqueda.
    public const string SinDistinguirMayusculas = "NOCASE";

    // EF Core guarda los Guid como texto en mayúsculas.
    public static string IdIgualA(Guid id) => $"\"Id\" = '{id.ToString().ToUpperInvariant()}'";
}
