using Ledger.Domain.Common;

namespace Ledger.Domain.Configuracion;

public sealed class ConfiguracionNegocio : Entidad
{
    public const int LongitudMaximaNombre = 120;

    public const int LongitudMaximaDocumento = 30;

    public const int LongitudMaximaTelefono = 30;

    public const int LongitudMaximaDireccion = 200;

    public const int LongitudMaximaMensaje = 200;

    // Hay una sola configuración por base: su Id es fijo y la base no admite otra.
    public static readonly Guid IdUnico = new("019b4000-0000-7000-8000-000000000102");

    private ConfiguracionNegocio(string nombreNegocio)
        : base(IdUnico) => NombreNegocio = nombreNegocio;

    public string NombreNegocio { get; private set; }

    public string? Documento { get; private set; }

    public string? Telefono { get; private set; }

    public string? Direccion { get; private set; }

    public string? MensajeDelRecibo { get; private set; }

    public FormatoDeRecibo FormatoDelRecibo { get; private set; } = FormatoDeRecibo.Tirilla;

    public Paleta Paleta { get; private set; } = Paleta.Petroleo;

    // Falso mientras falte terminar el asistente de primer uso; así se retoma si se cierra a la mitad.
    public bool AsistenteCompletado { get; private set; }

    // Nombre del archivo del logo propio; null = el logo de la marca que trae el programa.
    public string? Logo { get; private set; }

    public static Resultado<ConfiguracionNegocio> Crear(string? nombreNegocio)
    {
        var validacion = ValidarNombre(nombreNegocio);
        return validacion.EsExitoso
            ? Resultado.Exito(new ConfiguracionNegocio(nombreNegocio!.Trim()))
            : Resultado.Fallo<ConfiguracionNegocio>(validacion.Error!);
    }

    public Resultado ActualizarDatos(string? nombreNegocio, DatosDelRecibo recibo)
    {
        ArgumentNullException.ThrowIfNull(recibo);

        var validacion = ValidarNombre(nombreNegocio);
        if (!validacion.EsExitoso)
        {
            return validacion;
        }

        string? doc = Limpiar(recibo.Documento);
        string? tel = Limpiar(recibo.Telefono);
        string? dir = Limpiar(recibo.Direccion);
        string? mensaje = Limpiar(recibo.Mensaje);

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

        if (mensaje?.Length > LongitudMaximaMensaje)
        {
            return Resultado.Fallo($"El mensaje del recibo no puede tener más de {LongitudMaximaMensaje} caracteres.");
        }

        if (!Enum.IsDefined(recibo.Formato))
        {
            return Resultado.Fallo("Elija un formato de recibo válido.");
        }

        NombreNegocio = nombreNegocio!.Trim();
        Documento = doc;
        Telefono = tel;
        Direccion = dir;
        MensajeDelRecibo = mensaje;
        FormatoDelRecibo = recibo.Formato;
        return Resultado.Exito();
    }

    public Resultado CambiarPaleta(Paleta paleta)
    {
        if (!Enum.IsDefined(paleta))
        {
            return Resultado.Fallo("Elija una paleta de colores válida.");
        }

        Paleta = paleta;
        return Resultado.Exito();
    }

    public void CompletarAsistente() => AsistenteCompletado = true;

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
