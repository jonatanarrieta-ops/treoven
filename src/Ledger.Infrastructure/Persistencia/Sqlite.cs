namespace Ledger.Infrastructure.Persistencia;

public static class Sqlite
{
    // Solo ignora mayúsculas de letras ASCII; para buscar sin tildes se usa TextoDeBusqueda.
    public const string SinDistinguirMayusculas = "NOCASE";

    // EF Core guarda los Guid como texto en mayúsculas.
    public static string IdIgualA(Guid id) => $"\"Id\" = '{id.ToString().ToUpperInvariant()}'";
}
