using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Wpf.Ui.Controls;

namespace Ivranoq.Desktop.Common;

public sealed class ListaDeFichas : VirtualizingItemsControl
{
    // Si no, el ScrollViewer de la plantilla usaría las flechas para deslizar.
    protected override bool HandlesScrolling => true;

    public void TraerALaVista(int indice)
    {
        UpdateLayout();
        if (!SeVeEntera(indice))
        {
            PanelDe(this)?.BringIndexIntoViewPublic(indice);
            UpdateLayout();
        }
    }

    public void Enfocar(int indice) => Ficha(indice)?.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));

    protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkElementAutomationPeer(this);

    private bool SeVeEntera(int indice)
    {
        if (Ficha(indice) is not { } ficha)
        {
            return false;
        }

        double arriba = ficha.TranslatePoint(default, this).Y;
        return arriba >= 0 && arriba + ficha.ActualHeight <= ActualHeight;
    }

    private FrameworkElement? Ficha(int indice) => ItemContainerGenerator.ContainerFromIndex(indice) as FrameworkElement;

    private static VirtualizingPanel? PanelDe(DependencyObject raiz) =>
        raiz as VirtualizingPanel
        ?? Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(raiz))
            .Select(i => PanelDe(VisualTreeHelper.GetChild(raiz, i)))
            .FirstOrDefault(p => p is not null);
}
