using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Ivranoq.Desktop.Common;

// Una lista guarda la posición aunque cambien sus filas, y al filtrarla o recargarla abriría por la mitad.
public static class ListaDesdeArriba
{
    public static void Conectar(ListBox lista)
    {
        ArgumentNullException.ThrowIfNull(lista);
        ((INotifyCollectionChanged)lista.Items).CollectionChanged += (_, e) =>
        {
            if (e.Action == NotifyCollectionChangedAction.Reset)
            {
                Desplazamiento(lista)?.ScrollToTop();
            }
        };
    }

    private static ScrollViewer? Desplazamiento(DependencyObject elemento) =>
        elemento as ScrollViewer
        ?? (VisualTreeHelper.GetChildrenCount(elemento) > 0 ? Desplazamiento(VisualTreeHelper.GetChild(elemento, 0)) : null);
}
