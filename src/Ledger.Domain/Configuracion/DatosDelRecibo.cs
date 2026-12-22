namespace Ledger.Domain.Configuracion;

public enum FormatoDeRecibo
{
    Tirilla = 1,
    MediaCarta = 2,
}

// Lo que sale impreso en el recibo además del nombre y el logo.
public sealed record DatosDelRecibo(
    string? Documento, string? Telefono, string? Direccion, string? Mensaje, FormatoDeRecibo Formato);
