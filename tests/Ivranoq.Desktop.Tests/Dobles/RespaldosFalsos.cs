using Ivranoq.Application.Respaldos;
using Ivranoq.Domain.Common;

namespace Ivranoq.Desktop.Tests.Dobles;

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

    public Task<Resultado<string>> CrearManualAsync(string? carpeta, CancellationToken cancellationToken = default)
    {
        CarpetasPedidas.Add(carpeta);
        return Task.FromResult(Resultado.Exito(carpeta ?? string.Empty));
    }

    public List<string?> CarpetasPedidas { get; } = [];

    public DateTime UltimoAutomatico { get; set; } = new(2026, 12, 2, 15, 0, 0);

    public bool SinRespaldos { get; set; }

    public Exception? FallaAlListar { get; set; }

    public Task<IReadOnlyList<RespaldoResumen>> ListarAsync(CancellationToken cancellationToken = default)
    {
        if (FallaAlListar is not null)
        {
            throw FallaAlListar;
        }

        Lecturas++;
        return Task.FromResult<IReadOnlyList<RespaldoResumen>>(SinRespaldos ? [] :
        [
            new(@"C:\datos\respaldos\respaldo-automatico-2026-12-02.zip", "respaldo-automatico-2026-12-02.zip", UltimoAutomatico, TipoDeRespaldo.Automatico, 2_000_000),
            new(@"C:\datos\respaldos\respaldo-automatico-2026-12-01.zip", "respaldo-automatico-2026-12-01.zip", new DateTime(2026, 12, 1, 9, 0, 0), TipoDeRespaldo.Automatico, 1_900_000),
        ]);
    }

    // Mientras no se complete, la restauración sigue en curso.
    public Task<FinDeLaRestauracion> Restauracion { get; set; } =
        Task.FromResult(FinDeLaRestauracion.Completa);

    public async Task<FinDeLaRestauracion> RestaurarAsync(
        string? archivo, string? contrasena, CancellationToken cancellationToken = default)
    {
        if (contrasena != Correcta)
        {
            return FinDeLaRestauracion.Fallo("La contraseña no es correcta.");
        }

        Restaurado = archivo;
        return await Restauracion;
    }
}
