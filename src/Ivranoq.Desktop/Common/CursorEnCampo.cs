using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Ivranoq.Desktop.Common;

public static class CursorEnCampo
{
    public static void Llevar(Control campo)
    {
        ArgumentNullException.ThrowIfNull(campo);
        campo.Focus();
        if (Keyboard.FocusedElement is TextBox texto)
        {
            texto.SelectAll();
        }
    }

    // GotFocus no llega al volver de otra ventana o de un menú, y así no se selecciona lo que se estaba escribiendo.
    // Se selecciona en GotKeyboardFocus, que llega después, porque los campos de WPF-UI quitan la selección al recibir el foco.
    public static void SeleccionarAlLlegarConTab(FrameworkElement raiz)
    {
        ArgumentNullException.ThrowIfNull(raiz);

        bool llegaConTab = false;
        TextBox? porSeleccionar = null;
        raiz.PreviewKeyDown += (_, e) => llegaConTab = e.Key == Key.Tab;
        raiz.PreviewMouseDown += (_, _) => llegaConTab = false;
        raiz.AddHandler(UIElement.GotFocusEvent, new RoutedEventHandler((_, e) =>
            porSeleccionar = llegaConTab ? e.OriginalSource as TextBox : null));
        raiz.AddHandler(Keyboard.GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler((_, e) =>
        {
            if (porSeleccionar is not null && ReferenceEquals(e.OriginalSource, porSeleccionar))
            {
                porSeleccionar.SelectAll();
            }

            porSeleccionar = null;
        }));
    }
}
