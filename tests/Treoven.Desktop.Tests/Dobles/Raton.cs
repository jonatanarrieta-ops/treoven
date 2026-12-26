using System.Windows;
using System.Windows.Input;

namespace Treoven.Desktop.Tests.Dobles;

internal static class Raton
{
    // Lanza el evento sobre el control, así que no importa dónde esté el puntero.
    public static void Presionar(UIElement control)
    {
        foreach (var evento in new[] { Mouse.PreviewMouseDownEvent, Mouse.MouseDownEvent })
        {
            control.RaiseEvent(
                new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = evento });
        }
    }
}
