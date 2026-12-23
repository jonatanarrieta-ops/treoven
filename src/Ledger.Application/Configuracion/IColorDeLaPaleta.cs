using Ledger.Domain.Configuracion;

namespace Ledger.Application.Configuracion;

public readonly record struct ColorDeMarca(byte Rojo, byte Verde, byte Azul);

// El color principal de una paleta, para los documentos. Los colores solo existen en el tema del programa (ADR-0007).
public interface IColorDeLaPaleta
{
    ColorDeMarca De(Paleta paleta);
}
