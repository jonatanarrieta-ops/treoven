namespace Ledger.Application.Caja;

public interface IDocumentoDeCaja
{
    // El cierre en PDF. Si no se puede escribir lanza IOException o UnauthorizedAccessException, y el archivo que hubiera en esa
    // ruta queda como estaba.
    Task GuardarAsync(DiaDeCaja caja, string ruta, CancellationToken cancellationToken = default);
}
