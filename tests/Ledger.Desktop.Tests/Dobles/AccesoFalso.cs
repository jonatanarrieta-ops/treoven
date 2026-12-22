using Ledger.Application.Seguridad;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Tests.Dobles;

internal sealed class AccesoFalso : IServicioDeAcceso
{
    public const string Correcta = "Actual-1234";

    public const string CodigoGenerado = "ABCD-EFGH";

    private const string Error = "La contraseña no es correcta.";

    public Task<EstadoDeAcceso> ObtenerEstadoAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<Resultado<string>> ConfigurarPrimerUsoAsync(
        string? nombreNegocio, string? contrasena, string? confirmacion, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<Resultado> IniciarSesionAsync(string? contrasena, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<Resultado> CambiarContrasenaAsync(
        string? actual, string? nueva, string? confirmacion, CancellationToken cancellationToken = default) =>
        Task.FromResult(actual == Correcta ? Resultado.Exito() : Resultado.Fallo(Error));

    public Task<Resultado<string>> RecuperarAccesoAsync(
        string? codigo, string? nueva, string? confirmacion, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<Resultado<string>> GenerarNuevoCodigoAsync(string? contrasena, CancellationToken cancellationToken = default) =>
        Task.FromResult(contrasena == Correcta ? Resultado.Exito(CodigoGenerado) : Resultado.Fallo<string>(Error));
}
