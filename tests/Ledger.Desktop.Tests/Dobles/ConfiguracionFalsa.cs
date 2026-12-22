using Ledger.Application.Configuracion;
using Ledger.Domain.Common;
using Ledger.Domain.Configuracion;

namespace Ledger.Desktop.Tests.Dobles;

internal sealed class ConfiguracionFalsa : IServicioDeConfiguracion
{
    public IdentidadDelNegocio Identidad { get; set; } = new(NombreNegocio: null, RutaDelLogo: null, Paleta.Petroleo);

    public string? ErrorAlCambiarPaleta { get; set; }

    public Task<IdentidadDelNegocio> ObtenerIdentidadAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Identidad);

    public Task<Resultado> CambiarPaletaAsync(Paleta paleta, CancellationToken cancellationToken = default) =>
        Task.FromResult(ErrorAlCambiarPaleta is null ? Resultado.Exito() : Resultado.Fallo(ErrorAlCambiarPaleta));

    public Task<Resultado> CambiarLogoAsync(string? rutaOrigen, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<DatosNegocio> ObtenerAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public Task<Resultado> GuardarAsync(DatosNegocio datos, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}
