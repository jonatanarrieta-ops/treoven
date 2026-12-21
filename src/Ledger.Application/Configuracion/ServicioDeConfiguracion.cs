using Ledger.Domain.Common;
using Ledger.Domain.Configuracion;

namespace Ledger.Application.Configuracion;

public sealed record DatosNegocio(
    string NombreNegocio, string? Documento, string? Telefono, string? Direccion);

public interface IConfiguracionNegocioRepository
{
    Task<ConfiguracionNegocio?> ObtenerAsync(CancellationToken cancellationToken);

    Task ActualizarAsync(ConfiguracionNegocio configuracion, CancellationToken cancellationToken);
}

public interface IAlmacenDeLogo
{
    Task<Resultado<string>> GuardarAsync(string rutaOrigen, CancellationToken cancellationToken);

    string Ruta(string nombre);

    void Eliminar(string nombre);
}

public interface IServicioDeConfiguracion
{
    // Ruta del logo propio, o null si se usa el de la marca.
    Task<string?> ObtenerRutaDelLogoAsync(CancellationToken cancellationToken = default);

    // Con ruta null vuelve al logo de la marca.
    Task<Resultado> CambiarLogoAsync(string? rutaOrigen, CancellationToken cancellationToken = default);

    Task<DatosNegocio> ObtenerAsync(CancellationToken cancellationToken = default);

    Task<Resultado> GuardarAsync(DatosNegocio datos, CancellationToken cancellationToken = default);
}

public sealed class ServicioDeConfiguracion(IConfiguracionNegocioRepository repositorio, IAlmacenDeLogo logos)
    : IServicioDeConfiguracion
{
    public async Task<string?> ObtenerRutaDelLogoAsync(CancellationToken cancellationToken = default)
    {
        // Antes del primer uso todavía no hay configuración: se usa el logo de la marca.
        var configuracion = await repositorio.ObtenerAsync(cancellationToken);
        if (configuracion?.Logo is null)
        {
            return null;
        }

        string ruta = logos.Ruta(configuracion.Logo);
        return File.Exists(ruta) ? ruta : null;
    }

    public async Task<Resultado> CambiarLogoAsync(string? rutaOrigen, CancellationToken cancellationToken = default)
    {
        var configuracion = await ObtenerConfiguracionAsync(cancellationToken);
        string? anterior = configuracion.Logo;
        string? nuevo = null;
        if (rutaOrigen is not null)
        {
            var guardado = await logos.GuardarAsync(rutaOrigen, cancellationToken);
            if (!guardado.EsExitoso)
            {
                return Resultado.Fallo(guardado.Error!);
            }

            nuevo = guardado.Valor;
        }

        configuracion.CambiarLogo(nuevo);
        await repositorio.ActualizarAsync(configuracion, cancellationToken);
        if (anterior is not null)
        {
            logos.Eliminar(anterior);
        }

        return Resultado.Exito();
    }

    public async Task<DatosNegocio> ObtenerAsync(CancellationToken cancellationToken = default)
    {
        var configuracion = await ObtenerConfiguracionAsync(cancellationToken);
        return new DatosNegocio(
            configuracion.NombreNegocio,
            configuracion.Documento,
            configuracion.Telefono,
            configuracion.Direccion);
    }

    public async Task<Resultado> GuardarAsync(DatosNegocio datos, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(datos);

        var configuracion = await ObtenerConfiguracionAsync(cancellationToken);
        var actualizacion = configuracion.ActualizarDatos(
            datos.NombreNegocio, datos.Documento, datos.Telefono, datos.Direccion);
        if (!actualizacion.EsExitoso)
        {
            return actualizacion;
        }

        await repositorio.ActualizarAsync(configuracion, cancellationToken);
        return Resultado.Exito();
    }

    private async Task<ConfiguracionNegocio> ObtenerConfiguracionAsync(CancellationToken cancellationToken) =>
        await repositorio.ObtenerAsync(cancellationToken)
        ?? throw new InvalidOperationException("La configuración no existe: falta el primer uso.");
}
