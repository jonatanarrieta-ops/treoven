using System.Windows.Media;
using Ledger.Domain.Configuracion;

namespace Ledger.Desktop.Tema;

// Los colores de una paleta. Del principal salen los demás, así cada una se define con un solo color.
public sealed record ColoresDePaleta(Paleta Paleta, string Nombre, Color Principal)
{
    public Color Oscuro => ConParte(Colors.Black, 0.72);

    public Color Claro => ConParte(Colors.White, 0.80);

    public Color Suave => ConParte(Colors.White, 0.10);

    // Las barras que acompañan a la resaltada.
    public Color Tenue => ConParte(Colors.White, 0.30);

    // No más oscura: encima van los textos ámbar y verde de los estados.
    public Color FilaElegida => ConParte(Colors.White, 0.08);

    // La parte es cuánto queda del principal; el resto lo pone el otro color.
    private Color ConParte(Color otro, double parte)
    {
        byte Canal(byte propio, byte ajeno) => (byte)Math.Round((propio * parte) + (ajeno * (1 - parte)));

        return Color.FromRgb(Canal(Principal.R, otro.R), Canal(Principal.G, otro.G), Canal(Principal.B, otro.B));
    }
}

public static class Paletas
{
    public static IReadOnlyList<ColoresDePaleta> Todas { get; } =
    [
        new(Paleta.Petroleo, "Petróleo", Color.FromRgb(0x0E, 0x74, 0x90)),
        new(Paleta.Indigo, "Índigo", Color.FromRgb(0x3F, 0x51, 0xB5)),
        new(Paleta.Bosque, "Bosque", Color.FromRgb(0x2F, 0x7A, 0x57)),
        new(Paleta.Vino, "Vino", Color.FromRgb(0x9B, 0x2C, 0x3F)),
        new(Paleta.Ambar, "Ámbar", Color.FromRgb(0xB4, 0x53, 0x09)),
        new(Paleta.Carbon, "Carbón", Color.FromRgb(0x3D, 0x44, 0x51)),
    ];

    public static ColoresDePaleta De(Paleta paleta) => Todas.FirstOrDefault(p => p.Paleta == paleta) ?? Todas[0];
}
