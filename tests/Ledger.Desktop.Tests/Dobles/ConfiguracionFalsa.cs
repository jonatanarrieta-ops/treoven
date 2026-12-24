using Ledger.Application.Configuracion;
using Ledger.Domain.Common;
using Ledger.Domain.Configuracion;

namespace Ledger.Desktop.Tests.Dobles;

internal sealed class ConfiguracionFalsa : IServicioDeConfiguracion
{
    public IdentidadDelNegocio Identidad { get; set; } = new(NombreNegocio: null, RutaDelLogo: null, Paleta.Petroleo);

    public FormatoDeRecibo Formato { get; set; } = FormatoDeRecibo.Tirilla;

    // Lo que demora en leerse, o el error con que termina.
    public Task Lectura { get; set; } = Task.CompletedTask;

    public string? ErrorAlCambiarPaleta { get; set; }

    public string? ErrorAlCambiarLogo { get; set; }

    public Task<IdentidadDelNegocio> ObtenerIdentidadAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Identidad);

    public Task<Resultado> CambiarPaletaAsync(Paleta paleta, CancellationToken cancellationToken = default) =>
        Task.FromResult(ErrorAlCambiarPaleta is null ? Resultado.Exito() : Resultado.Fallo(ErrorAlCambiarPaleta));

    public Task<Resultado> CambiarLogoAsync(string? rutaOrigen, CancellationToken cancellationToken = default)
    {
        if (ErrorAlCambiarLogo is not null)
        {
            return Task.FromResult(Resultado.Fallo(ErrorAlCambiarLogo));
        }

        Identidad = Identidad with { RutaDelLogo = rutaOrigen };
        return Task.FromResult(Resultado.Exito());
    }

    public async Task<DatosNegocio> ObtenerAsync(CancellationToken cancellationToken = default)
    {
        await Lectura;
        return new DatosNegocio(Identidad.NombreNegocio ?? string.Empty, new DatosDelRecibo(null, null, null, null, Formato));
    }

    public Task<Resultado> GuardarAsync(DatosNegocio datos, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}
