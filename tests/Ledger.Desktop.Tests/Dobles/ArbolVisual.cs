using System.Windows;
using System.Windows.Media;

namespace Ledger.Desktop.Tests.Dobles;

internal static class ArbolVisual
{
    // Todo lo que está dibujado dentro, también lo que va dentro de otro elemento del mismo tipo.
    public static IEnumerable<T> Descendientes<T>(DependencyObject raiz) =>
        Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(raiz))
            .Select(i => VisualTreeHelper.GetChild(raiz, i))
            .SelectMany(h => h is T encontrado ? Descendientes<T>(h).Prepend(encontrado) : Descendientes<T>(h));
}
