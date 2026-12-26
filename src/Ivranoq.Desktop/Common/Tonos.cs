using System.Windows.Controls;
using Wpf.Ui.Controls;

namespace Ivranoq.Desktop.Common;

public enum Tono
{
    Marca,
    Advertencia,
    Informacion,
}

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
