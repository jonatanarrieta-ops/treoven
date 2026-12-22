using System.Windows.Controls;

namespace Ledger.Desktop.Common;

// Lo elegido en una lista sigue a la vista después de filtrarla o recargarla, que la devuelve arriba.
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
