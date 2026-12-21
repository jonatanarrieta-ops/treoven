using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Wpf.Ui.Controls;

namespace Ledger.Desktop.Common;

public enum Tono
{
    Marca,
    Exito,
    Advertencia,
    Peligro,
    Informacion,
}

// Los colores de cada tono están en Tema/Marca.xaml como "Tono{Nombre}Fondo" y "Tono{Nombre}Icono".
public static class Tonos
{
    public static void Pintar(FrameworkElement dueno, Border? fondo, SymbolIcon? icono, Tono tono)
    {
        if (fondo is null || icono is null)
        {
            return;
        }

        fondo.Background = (Brush)dueno.FindResource($"Tono{tono}Fondo");
        icono.Foreground = (Brush)dueno.FindResource($"Tono{tono}Icono");
    }
}
