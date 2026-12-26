using System.Windows;
using System.Windows.Automation.Peers;

namespace Ivranoq.Desktop.Common;

public sealed class ImagenLeida(FrameworkElement dibujo, Func<string> lectura) : FrameworkElementAutomationPeer(dibujo)
{
    protected override string GetNameCore() => lectura();

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;
}
