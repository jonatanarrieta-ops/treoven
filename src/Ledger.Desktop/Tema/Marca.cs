using System.Windows;
using System.Windows.Media;
using Wpf.Ui.Appearance;

namespace Ledger.Desktop.Tema;

public static class Marca
{
    // Se fijan los cuatro tonos para que el botón principal salga exactamente del color de la marca; con un solo color
    // WPF-UI lo oscurece en el tema claro.
    public static void Aplicar(ResourceDictionary recursos)
    {
        var marca = (Color)recursos["ColorMarca"];
        var oscuro = (Color)recursos["ColorMarcaOscuro"];
        ApplicationAccentColorManager.Apply(marca, marca, Mezclar(marca, oscuro), oscuro);
    }

    private static Color Mezclar(Color a, Color b) =>
        Color.FromRgb((byte)((a.R + b.R) / 2), (byte)((a.G + b.G) / 2), (byte)((a.B + b.B) / 2));
}
