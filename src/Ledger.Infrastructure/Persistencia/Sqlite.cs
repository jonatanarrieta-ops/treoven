namespace Ledger.Infrastructure.Persistencia;

public static class Sqlite
{
    // Con esta intercalación "Bebidas" y "bebidas" cuentan como el mismo valor en índices únicos y comparaciones.
    // Solo ignora mayúsculas de letras ASCII; para buscar sin tildes se usa TextoDeBusqueda.
    public const string SinDistinguirMayusculas = "NOCASE";
}
