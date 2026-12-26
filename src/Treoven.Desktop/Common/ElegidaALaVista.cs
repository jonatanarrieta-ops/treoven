using System.Windows.Controls;

namespace Treoven.Desktop.Common;

public static class ElegidaALaVista
{
    public static void Conectar(ListBox lista)
    {
        ArgumentNullException.ThrowIfNull(lista);
        lista.SelectionChanged += (_, _) =>
        {
            if (lista.SelectedItem is { } elegida)
            {
                lista.ScrollIntoView(elegida);
            }
        };
    }
}
