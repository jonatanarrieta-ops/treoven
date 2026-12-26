using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Treoven.Desktop.Common;

// En WPF las flechas solo mueven el foco. Aquí también eligen, como en cualquier grupo de opciones.
public static class PistaConFlechas
{
    public static readonly DependencyProperty EligenProperty = DependencyProperty.RegisterAttached(
        "Eligen", typeof(bool), typeof(PistaConFlechas), new PropertyMetadata(false, AlCambiar));

    public static bool GetEligen(DependencyObject elemento)
    {
        ArgumentNullException.ThrowIfNull(elemento);
        return (bool)elemento.GetValue(EligenProperty);
    }

    public static void SetEligen(DependencyObject elemento, bool valor)
    {
        ArgumentNullException.ThrowIfNull(elemento);
        elemento.SetValue(EligenProperty, valor);
    }

    private static void AlCambiar(DependencyObject elemento, DependencyPropertyChangedEventArgs e)
    {
        if (elemento is not UIElement pista)
        {
            return;
        }

        pista.KeyDown -= AlPresionar;
        if ((bool)e.NewValue)
        {
            pista.KeyDown += AlPresionar;
        }
    }

    private static void AlPresionar(object sender, KeyEventArgs e)
    {
        int paso = e.Key switch
        {
            Key.Left or Key.Up => -1,
            Key.Right or Key.Down => 1,
            _ => 0,
        };
        if (paso == 0 || Keyboard.Modifiers != ModifierKeys.None
            || e.OriginalSource is not RadioButton { Parent: Panel panel } actual)
        {
            return;
        }

        var opciones = panel.Children.OfType<RadioButton>().ToList();
        var siguiente = opciones[(opciones.IndexOf(actual) + paso + opciones.Count) % opciones.Count];
        siguiente.SetCurrentValue(ToggleButton.IsCheckedProperty, true);
        siguiente.Focus();
        e.Handled = true;
    }
}
