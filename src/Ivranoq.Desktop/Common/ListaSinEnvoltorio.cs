using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace Ivranoq.Desktop.Common;

// Los lectores de pantalla ven directamente los controles de cada fila. El envoltorio que WPF pone a cada elemento lee
// sus datos internos y, si la lista se vuelve a llenar con elementos iguales, se queda con los controles que ya no están.
public sealed class ListaSinEnvoltorio : ItemsControl
{
    protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkElementAutomationPeer(this);
}
