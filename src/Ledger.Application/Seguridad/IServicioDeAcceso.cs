using Ledger.Domain.Common;

namespace Ledger.Application.Seguridad;

public enum EstadoDeAcceso
{
    RequierePrimerUso = 1,
    RequiereContrasena = 2,
}

public interface IServicioDeAcceso
{
    Task<EstadoDeAcceso> ObtenerEstadoAsync(CancellationToken cancellationToken = default);

    Task<Resultado<string>> ConfigurarPrimerUsoAsync(
        string? nombreNegocio, string? contrasena, string? confirmacion, CancellationToken cancellationToken = default);

    Task<Resultado> IniciarSesionAsync(string? contrasena, CancellationToken cancellationToken = default);

    Task<Resultado> CambiarContrasenaAsync(
        string? actual, string? nueva, string? confirmacion, CancellationToken cancellationToken = default);

    Task<Resultado<string>> RecuperarAccesoAsync(
        string? codigo, string? nueva, string? confirmacion, CancellationToken cancellationToken = default);

    Task<Resultado<string>> GenerarNuevoCodigoAsync(string? contrasena, CancellationToken cancellationToken = default);
}
