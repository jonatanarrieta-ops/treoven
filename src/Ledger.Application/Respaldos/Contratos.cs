using Ledger.Domain.Common;

namespace Ledger.Application.Respaldos;

public enum TipoDeRespaldo
{
    Automatico = 1,
    Manual = 2,
    AntesDeRestaurar = 3,
    AntesDeActualizar = 4,
}

public sealed record ArchivoDeRespaldo(string Ruta, DateTime Fecha, long Bytes);

public sealed record RespaldoResumen(string Ruta, string Nombre, DateTime Fecha, TipoDeRespaldo Tipo, long Bytes);

public enum FinDeLaRestauracion
{
    Completa = 1,

    // La base no cambió, pero las fotos solo vuelven a su sitio al abrir el programa otra vez.
    FaltaDevolverLasFotos = 2,
}

public sealed class RestauracionAMediasException(Exception causa)
    : Exception("No se pudo restaurar, y tampoco devolver las fotos a su sitio.", causa);

// Los problemas de disco, memoria USB o permisos salen como IOException o UnauthorizedAccessException, y un archivo dañado
// como InvalidDataException.
public interface IAlmacenDeRespaldos
{
    string CarpetaPropia { get; }

    // Devuelve la ruta usada: si ese nombre ya existe, no lo pisa y le agrega "-2", "-3"…
    Task<string> CrearAsync(string archivoZip, CancellationToken cancellationToken);

    Task<IReadOnlyList<ArchivoDeRespaldo>> ListarAsync(string carpeta, CancellationToken cancellationToken);

    Task<Resultado> ValidarAsync(string archivoZip, CancellationToken cancellationToken);

    // Si falla con cualquier error que no sea RestauracionAMediasException, los datos quedan como estaban.
    Task RestaurarAsync(string archivoZip, CancellationToken cancellationToken);

    void Eliminar(string archivoZip);
}
