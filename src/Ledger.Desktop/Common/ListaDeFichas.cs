using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Wpf.Ui.Controls;

namespace Ledger.Desktop.Common;

// Fichas, cada una con su botón: la vitrina de Vender, las tarjetas de Clientes y los renglones de Gastos.
public sealed class ListaDeFichas : VirtualizingItemsControl
{
    // Las flechas pasan de una ficha a otra; si no, el ScrollViewer de la plantilla las usaría para deslizar.
    protected override bool HandlesScrolling => true;

    // Desliza solo si la ficha no se ve entera.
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

    // Los lectores de pantalla ven directamente los botones de las fichas. Con el envoltorio que WPF pone a cada elemento
    // leerían sus datos internos y, después de buscar o de guardar, se quedarían con fichas que ya no están.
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
