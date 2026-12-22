using Ledger.Domain.Common;
using Ledger.Domain.Configuracion;

namespace Ledger.Application.Configuracion;

public sealed record DatosNegocio(string NombreNegocio, DatosDelRecibo Recibo);

// Lo que distingue a un negocio en pantalla. Sin nombre mientras no se haya hecho el primer uso.
public sealed record IdentidadDelNegocio(string? NombreNegocio, string? RutaDelLogo, Paleta Paleta);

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
    // La ruta del logo es null si no hay uno propio o falta su archivo.
    Task<IdentidadDelNegocio> ObtenerIdentidadAsync(CancellationToken cancellationToken = default);

    Task<Resultado> CambiarPaletaAsync(Paleta paleta, CancellationToken cancellationToken = default);

    // Con ruta null quita el logo propio.
    Task<Resultado> CambiarLogoAsync(string? rutaOrigen, CancellationToken cancellationToken = default);

    Task<DatosNegocio> ObtenerAsync(CancellationToken cancellationToken = default);

    Task<Resultado> GuardarAsync(DatosNegocio datos, CancellationToken cancellationToken = default);
}

public sealed class ServicioDeConfiguracion(IConfiguracionNegocioRepository repositorio, IAlmacenDeLogo logos)
    : IServicioDeConfiguracion
{
    public async Task<IdentidadDelNegocio> ObtenerIdentidadAsync(CancellationToken cancellationToken = default)
    {
        // Antes del primer uso todavía no hay configuración: se usa la identidad por defecto.
        var configuracion = await repositorio.ObtenerAsync(cancellationToken);
        if (configuracion is null)
        {
            return new IdentidadDelNegocio(NombreNegocio: null, RutaDelLogo: null, Paleta.Petroleo);
        }

        string? ruta = configuracion.Logo is null ? null : logos.Ruta(configuracion.Logo);
        return new IdentidadDelNegocio(
            configuracion.NombreNegocio, File.Exists(ruta) ? ruta : null, configuracion.Paleta);
    }

    public async Task<Resultado> CambiarPaletaAsync(Paleta paleta, CancellationToken cancellationToken = default)
    {
        var configuracion = await ObtenerConfiguracionAsync(cancellationToken);
        var cambio = configuracion.CambiarPaleta(paleta);
        if (cambio.EsExitoso)
        {
            await repositorio.ActualizarAsync(configuracion, cancellationToken);
        }

        return cambio;
    }

    public async Task<Resultado> CambiarLogoAsync(string? rutaOrigen, CancellationToken cancellationToken = default)
    {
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

        string? anterior;
        try
        {
            // Se lee después de procesar la imagen, que demora: se guarda completa, y lo leído antes desharía otro
            // ajuste cambiado mientras tanto.
            var configuracion = await ObtenerConfiguracionAsync(cancellationToken);
            anterior = configuracion.Logo;
            configuracion.CambiarLogo(nuevo);
            await repositorio.ActualizarAsync(configuracion, cancellationToken);
        }
        catch when (nuevo is not null)
        {
            logos.Eliminar(nuevo);
            throw;
        }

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
            new DatosDelRecibo(
                configuracion.Documento,
                configuracion.Telefono,
                configuracion.Direccion,
                configuracion.MensajeDelRecibo,
                configuracion.FormatoDelRecibo));
    }

    public async Task<Resultado> GuardarAsync(DatosNegocio datos, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(datos);

        var configuracion = await ObtenerConfiguracionAsync(cancellationToken);
        var actualizacion = configuracion.ActualizarDatos(datos.NombreNegocio, datos.Recibo);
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
