using System.Windows.Automation.Peers;
using Wpf.Ui.Controls;

namespace Ledger.Desktop.Ventas.Vender;

public sealed class ListaDeFichas : VirtualizingItemsControl
{
    // Las flechas pasan de una ficha a otra; si no, el ScrollViewer de la plantilla las usaría para deslizar.
    protected override bool HandlesScrolling => true;

    // Los lectores de pantalla ven directamente los botones de las fichas. Con el envoltorio que WPF pone a cada elemento
    // leerían los datos internos del producto y, después de buscar o de vender, se quedarían con fichas que ya no están.
    protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkElementAutomationPeer(this);
}
