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

// Un respaldo es un .zip con la base de datos y las fotos de los productos.
public interface IAlmacenDeRespaldos
{
    // Carpeta del programa donde quedan los automáticos y las copias de seguridad propias.
    string CarpetaPropia { get; }

    Task CrearAsync(string archivoZip, CancellationToken cancellationToken);

    Task<IReadOnlyList<ArchivoDeRespaldo>> ListarAsync(string carpeta, CancellationToken cancellationToken);

    // Revisa que el archivo sea un respaldo de Ledger que este programa sabe abrir.
    Task<Resultado> ValidarAsync(string archivoZip, CancellationToken cancellationToken);

    // Reemplaza la base de datos y las fotos actuales por las del respaldo.
    Task RestaurarAsync(string archivoZip, CancellationToken cancellationToken);

    void Eliminar(string archivoZip);
}
