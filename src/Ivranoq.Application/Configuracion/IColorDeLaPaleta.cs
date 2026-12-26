using Ivranoq.Domain.Configuracion;

namespace Ivranoq.Application.Configuracion;

public readonly record struct ColorDeMarca(byte Rojo, byte Verde, byte Azul);

// Los colores solo existen en el tema del programa (ADR-0007).
public interface IColorDeLaPaleta
{
    ColorDeMarca De(Paleta paleta);
}
