using System.Windows;
using System.Windows.Automation.Peers;

namespace Ledger.Desktop.Common;

// Un dibujo se lee como una imagen, con lo que su lectura diga en ese momento.
public sealed class ImagenLeida(FrameworkElement dibujo, Func<string> lectura) : FrameworkElementAutomationPeer(dibujo)
{
    protected override string GetNameCore() => lectura();

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;
}
