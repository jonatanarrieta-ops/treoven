namespace Ivranoq.Domain.Configuracion;

public enum FormatoDeRecibo
{
    Tirilla = 1,
    MediaCarta = 2,
}

public sealed record DatosDelRecibo(
    string? Documento, string? Telefono, string? Direccion, string? Mensaje, FormatoDeRecibo Formato);
