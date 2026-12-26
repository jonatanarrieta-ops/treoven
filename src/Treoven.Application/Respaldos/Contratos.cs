using Treoven.Domain.Common;

namespace Treoven.Application.Respaldos;

public enum TipoDeRespaldo
{
    Automatico = 1,
    Manual = 2,
    AntesDeRestaurar = 3,
    AntesDeActualizar = 4,
}

public sealed record ArchivoDeRespaldo(string Ruta, DateTime Fecha, long Bytes);

public sealed record RespaldoResumen(string Ruta, string Nombre, DateTime Fecha, TipoDeRespaldo Tipo, long Bytes);

// No es un Resultado porque una restauración puede fallar y aun así obligar a reiniciar.
public sealed record FinDeLaRestauracion
{
    private FinDeLaRestauracion(string? error, bool hayQueReiniciar)
    {
        Error = error;
        HayQueReiniciar = hayQueReiniciar;
    }

    public static FinDeLaRestauracion Completa { get; } = new(null, hayQueReiniciar: true);

    public string? Error { get; }

    public bool HayQueReiniciar { get; }

    public static FinDeLaRestauracion Fallo(string error) => new(error, hayQueReiniciar: false);

    public static FinDeLaRestauracion FalloYHayQueReiniciar(string error) => new(error, hayQueReiniciar: true);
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

    // Si no se puede borrar, solo lo registra.
    void Eliminar(string archivoZip);
}
