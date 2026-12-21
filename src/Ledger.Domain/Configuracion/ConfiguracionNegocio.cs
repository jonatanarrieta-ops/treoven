using Ledger.Domain.Common;

namespace Ledger.Domain.Configuracion;

public sealed class ConfiguracionNegocio : Entidad
{
    public const int LongitudMaximaNombre = 120;

    public const int LongitudMaximaDocumento = 30;

    public const int LongitudMaximaTelefono = 30;

    public const int LongitudMaximaDireccion = 200;

    // Hay una sola configuración por base: su Id es fijo y la base no admite otra.
    public static readonly Guid IdUnico = new("019b4000-0000-7000-8000-000000000102");

    private ConfiguracionNegocio(string nombreNegocio)
        : base(IdUnico) => NombreNegocio = nombreNegocio;

    public string NombreNegocio { get; private set; }

    public string? Documento { get; private set; }

    public string? Telefono { get; private set; }

    public string? Direccion { get; private set; }

    // Nombre del archivo del logo propio; null = el logo de la marca que trae el programa.
    public string? Logo { get; private set; }

    public static Resultado<ConfiguracionNegocio> Crear(string? nombreNegocio)
    {
        var validacion = ValidarNombre(nombreNegocio);
        return validacion.EsExitoso
            ? Resultado.Exito(new ConfiguracionNegocio(nombreNegocio!.Trim()))
            : Resultado.Fallo<ConfiguracionNegocio>(validacion.Error!);
    }

    public Resultado ActualizarDatos(string? nombreNegocio, string? documento, string? telefono, string? direccion)
    {
        var validacion = ValidarNombre(nombreNegocio);
        if (!validacion.EsExitoso)
        {
            return validacion;
        }

        string? doc = Limpiar(documento);
        string? tel = Limpiar(telefono);
        string? dir = Limpiar(direccion);

        if (doc?.Length > LongitudMaximaDocumento)
        {
            return Resultado.Fallo($"El documento no puede tener más de {LongitudMaximaDocumento} caracteres.");
        }

        if (tel?.Length > LongitudMaximaTelefono)
        {
            return Resultado.Fallo($"El teléfono no puede tener más de {LongitudMaximaTelefono} caracteres.");
        }

        if (dir?.Length > LongitudMaximaDireccion)
        {
            return Resultado.Fallo($"La dirección no puede tener más de {LongitudMaximaDireccion} caracteres.");
        }

        NombreNegocio = nombreNegocio!.Trim();
        Documento = doc;
        Telefono = tel;
        Direccion = dir;
        return Resultado.Exito();
    }

    public void CambiarLogo(string? logo) => Logo = string.IsNullOrWhiteSpace(logo) ? null : logo.Trim();

    private static Resultado ValidarNombre(string? nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
        {
            return Resultado.Fallo("Escriba el nombre del negocio.");
        }

        return nombre.Trim().Length > LongitudMaximaNombre
            ? Resultado.Fallo($"El nombre del negocio no puede tener más de {LongitudMaximaNombre} caracteres.")
            : Resultado.Exito();
    }

    private static string? Limpiar(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}
