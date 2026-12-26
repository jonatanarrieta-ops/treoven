using System.Reflection;
using System.Windows;
using System.Windows.Controls;

namespace Ivranoq.Desktop.Tests.Dobles;

internal static class AyudaFlotante
{
    // WPF pregunta con este evento antes de mostrar la ayuda, y no la muestra si alguien lo da por atendido.
    public static bool Sale(FrameworkElement elemento)
    {
        var pregunta = (ToolTipEventArgs)Activator.CreateInstance(
            typeof(ToolTipEventArgs), BindingFlags.Instance | BindingFlags.NonPublic, null, [true], null)!;
        elemento.RaiseEvent(pregunta);
        return elemento.ToolTip is not null && !pregunta.Handled;
    }
}
