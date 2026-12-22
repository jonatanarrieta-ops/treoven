using System.IO;
using Ledger.Application.Configuracion;
using Ledger.Desktop.Common;
using Ledger.Domain.Common;
using Ledger.Domain.Configuracion;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ledger.Desktop.Tests.Common;

public sealed class MarcaDelNegocioTests : IDisposable
{
    private readonly string _logoDanado = Path.Combine(Path.GetTempPath(), $"logo-danado-{Guid.NewGuid():N}.png");

    [Fact]
    public async Task Cargar_ConUnLogoDanado_NoFallaYUsaElDeLaMarca()
    {
        await File.WriteAllTextAsync(_logoDanado, "esto no es una imagen", TestContext.Current.CancellationToken);
        var marca = new MarcaDelNegocio(new ConfiguracionConLogo(_logoDanado), NullLogger<MarcaDelNegocio>.Instance);

        await marca.CargarAsync();

        marca.TieneLogoPropio.ShouldBeFalse();
    }

    public void Dispose() => File.Delete(_logoDanado);

    private sealed class ConfiguracionConLogo(string ruta) : IServicioDeConfiguracion
    {
        public Task<IdentidadDelNegocio> ObtenerIdentidadAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new IdentidadDelNegocio("Mi Negocio", ruta, Paleta.Petroleo));

        public Task<Resultado> CambiarPaletaAsync(Paleta paleta, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Resultado> CambiarLogoAsync(string? rutaOrigen, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<DatosNegocio> ObtenerAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<Resultado> GuardarAsync(DatosNegocio datos, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
