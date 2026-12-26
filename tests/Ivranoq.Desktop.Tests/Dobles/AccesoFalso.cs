using Ivranoq.Application.Seguridad;
using Ivranoq.Domain.Common;

namespace Ivranoq.Desktop.Tests.Dobles;

internal sealed class AccesoFalso : IServicioDeAcceso
{
    public const string Correcta = "Actual-1234";

    public const string CodigoGenerado = "ABCD-EFGH";

    public const string CodigoAnterior = "JKLM-NPQR";

    private const string Error = "La contraseña no es correcta.";

    public Func<string?, string?, string?, Task<Resultado<string>>>? AlConfigurar { get; set; }

    public Task Espera { get; set; } = Task.CompletedTask;

    public Task<Resultado<string>> ConfigurarPrimerUsoAsync(
        string? nombreNegocio, string? contrasena, string? confirmacion, CancellationToken cancellationToken = default) =>
        AlConfigurar?.Invoke(nombreNegocio, contrasena, confirmacion) ?? throw new NotSupportedException();

    public Task<Resultado> IniciarSesionAsync(string? contrasena, CancellationToken cancellationToken = default) =>
        Task.FromResult(contrasena == Correcta ? Resultado.Exito() : Resultado.Fallo(Error));

    public async Task<Resultado> CambiarContrasenaAsync(
        string? actual, string? nueva, string? confirmacion, CancellationToken cancellationToken = default)
    {
        await Espera;
        return actual == Correcta ? Resultado.Exito() : Resultado.Fallo(Error);
    }

    public Task<Resultado<string>> RecuperarAccesoAsync(
        string? codigo, string? nueva, string? confirmacion, CancellationToken cancellationToken = default) =>
        Task.FromResult(codigo == CodigoAnterior
            ? Resultado.Exito(CodigoGenerado)
            : Resultado.Fallo<string>("El código no es correcto."));

    public async Task<Resultado<string>> GenerarNuevoCodigoAsync(string? contrasena, CancellationToken cancellationToken = default)
    {
        await Espera;
        return contrasena == Correcta ? Resultado.Exito(CodigoGenerado) : Resultado.Fallo<string>(Error);
    }
}
