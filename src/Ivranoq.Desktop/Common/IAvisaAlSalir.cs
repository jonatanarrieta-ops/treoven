namespace Ivranoq.Desktop.Common;

// La ventana principal pregunta con esta advertencia antes de cambiar de página o de cerrarse.
public interface IAvisaAlSalir
{
    string? AdvertenciaAlSalir { get; }
}
