using System.Windows.Controls;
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

// Los colores de cada tono son los recursos "Tono{Nombre}Fondo" y "Tono{Nombre}Icono" (Tema).
public static class Tonos
{
    public static void Pintar(Border? fondo, SymbolIcon? icono, Tono tono)
    {
        if (fondo is null || icono is null)
        {
            return;
        }

        fondo.SetResourceReference(Border.BackgroundProperty, $"Tono{tono}Fondo");
        icono.SetResourceReference(IconElement.ForegroundProperty, $"Tono{tono}Icono");
    }
}
