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
    // se sigue escribiendo. Por eso GotFocus y no GotKeyboardFocus, que también se da al volver.
    public static void SeleccionarAlLlegarConTab(FrameworkElement raiz)
    {
        ArgumentNullException.ThrowIfNull(raiz);

        bool llegaConTab = false;
        raiz.PreviewKeyDown += (_, e) => llegaConTab = e.Key == Key.Tab;
        raiz.PreviewMouseDown += (_, _) => llegaConTab = false;
        raiz.AddHandler(UIElement.GotFocusEvent, new RoutedEventHandler((_, e) =>
        {
            if (llegaConTab && e.OriginalSource is TextBox campo)
            {
                campo.SelectAll();
            }
        }));
    }
}
