namespace Ledger.Desktop.Common;

// Elemento de una lista desplegable; Id nulo representa "todos" o "ninguno".
public sealed record Opcion(Guid? Id, string Nombre);
