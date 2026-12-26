using Treoven.Domain.Configuracion;
using Treoven.Domain.Seguridad;

namespace Treoven.Application.Seguridad;

public interface IAccesoRepository
{
    Task<bool> ExisteAsync(CancellationToken cancellationToken);

    Task<Acceso?> ObtenerAsync(CancellationToken cancellationToken);

    Task ActualizarAsync(Acceso acceso, CancellationToken cancellationToken);

    Task CrearPrimerUsoAsync(Acceso acceso, ConfiguracionNegocio configuracion, CancellationToken cancellationToken);
}

public interface IProtectorDeSecretos
{
    Task<SecretoProtegido> ProtegerAsync(string secreto, CancellationToken cancellationToken);

    Task<bool> VerificarAsync(string secreto, SecretoProtegido protegido, CancellationToken cancellationToken);
}

public interface IGeneradorDeCodigos
{
    string GenerarCodigoRecuperacion();
}
