using Ledger.Application.Respaldos;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Tests.Dobles;

internal sealed class RespaldosFalsos : IServicioDeRespaldos
{
    public const string Correcta = "clave";

    public string? Restaurado { get; private set; }

    public int Lecturas { get; private set; }

    public string CarpetaPropia => @"C:\datos\respaldos";

    public Func<Resultado<bool>> Automatico { get; set; } = () => Resultado.Exito(false);

    public int AutomaticosPedidos { get; private set; }

    public Task<Resultado<bool>> CrearAutomaticoSiFaltaAsync(CancellationToken cancellationToken = default)
    {
        AutomaticosPedidos++;
        return Task.FromResult(Automatico());
    }

    public Task<Resultado<string>> CrearManualAsync(string? carpeta, CancellationToken cancellationToken = default) =>
        Task.FromResult(Resultado.Exito(carpeta ?? string.Empty));

    public Task<IReadOnlyList<RespaldoResumen>> ListarAsync(CancellationToken cancellationToken = default)
    {
        Lecturas++;
        return Task.FromResult<IReadOnlyList<RespaldoResumen>>(
        [
            new(@"C:\datos\respaldos\respaldo-automatico-2026-12-02.zip", "respaldo-automatico-2026-12-02.zip", new DateTime(2026, 12, 2, 15, 0, 0), TipoDeRespaldo.Automatico, 2_000_000),
            new(@"C:\datos\respaldos\respaldo-automatico-2026-12-01.zip", "respaldo-automatico-2026-12-01.zip", new DateTime(2026, 12, 1, 9, 0, 0), TipoDeRespaldo.Automatico, 1_900_000),
        ]);
    }

    public Task<Resultado> RestaurarAsync(string? archivo, string? contrasena, CancellationToken cancellationToken = default)
    {
        if (contrasena != Correcta)
        {
            return Task.FromResult(Resultado.Fallo("La contraseña no es correcta."));
        }

        Restaurado = archivo;
        return Task.FromResult(Resultado.Exito());
    }
}
