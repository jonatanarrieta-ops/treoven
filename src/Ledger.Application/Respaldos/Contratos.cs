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

public interface IAlmacenDeRespaldos
{
    string CarpetaPropia { get; }

    Task CrearAsync(string archivoZip, CancellationToken cancellationToken);

    Task<IReadOnlyList<ArchivoDeRespaldo>> ListarAsync(string carpeta, CancellationToken cancellationToken);

    Task<Resultado> ValidarAsync(string archivoZip, CancellationToken cancellationToken);

    Task RestaurarAsync(string archivoZip, CancellationToken cancellationToken);

    void Eliminar(string archivoZip);
}
