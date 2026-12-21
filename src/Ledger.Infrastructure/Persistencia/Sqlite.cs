namespace Ledger.Infrastructure.Persistencia;

public static class Sqlite
{
    // Con esta intercalación "Bebidas" y "bebidas" cuentan como el mismo valor en índices únicos y comparaciones.
    // Solo ignora mayúsculas de letras ASCII; para buscar sin tildes se usa TextoDeBusqueda.
    public const string SinDistinguirMayusculas = "NOCASE";

    // Condición de una restricción CHECK sobre la clave. EF Core guarda los Guid como texto en mayúsculas.
    public static string IdIgualA(Guid id) => $"\"Id\" = '{id.ToString().ToUpperInvariant()}'";
}
