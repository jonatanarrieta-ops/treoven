namespace Ledger.Application.Caja;

public interface IDocumentoDeCaja
{
    // Si no se puede escribir lanza IOException o UnauthorizedAccessException, y el archivo anterior queda igual.
    Task GuardarAsync(DiaDeCaja caja, string ruta, CancellationToken cancellationToken = default);
}
