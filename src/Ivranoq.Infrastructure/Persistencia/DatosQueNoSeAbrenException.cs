namespace Ivranoq.Infrastructure.Persistencia;

// Su mensaje se le muestra tal cual a la persona.
public sealed class DatosQueNoSeAbrenException(string mensaje, Exception? causa = null) : Exception(mensaje, causa);
