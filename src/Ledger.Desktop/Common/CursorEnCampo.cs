using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Ledger.Desktop.Common;

// Cuándo lo que se escriba reemplaza lo que el campo ya tenía.
public static class CursorEnCampo
{
    // Lleva el cursor a lo que hay que corregir, con su texto seleccionado.
    public static void Llevar(Control campo)
    {
        ArgumentNullException.ThrowIfNull(campo);
        campo.Focus();
        if (Keyboard.FocusedElement is TextBox texto)
        {
            texto.SelectAll();
        }
    }

    // Al llegar a un campo con Tab, lo que se escriba reemplaza lo que tenía. Al volver de otra ventana o de un menú no: ahí
    // se sigue escribiendo. Por eso lo decide GotFocus, que al volver no se da. Se selecciona en GotKeyboardFocus, que llega
    // después: los campos de WPF-UI quitan ahí la selección.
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
