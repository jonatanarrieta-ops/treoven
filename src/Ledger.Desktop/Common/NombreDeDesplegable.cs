using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;

namespace Ledger.Desktop.Common;

// En una desplegable donde se puede escribir, el foco va a su campo interno, y ese no tiene nombre: un lector de pantalla
// no diría qué se está llenando. El estilo de todas las desplegables le pasa el de ellas.
public static class NombreDeDesplegable
{
    private const string CampoInterno = "PART_EditableTextBox";

    public static readonly DependencyProperty LlegaAlCampoProperty = DependencyProperty.RegisterAttached(
        "LlegaAlCampo", typeof(bool), typeof(NombreDeDesplegable), new PropertyMetadata(false, AlCambiar));

    public static bool GetLlegaAlCampo(DependencyObject elemento)
    {
        ArgumentNullException.ThrowIfNull(elemento);
        return (bool)elemento.GetValue(LlegaAlCampoProperty);
    }

    public static void SetLlegaAlCampo(DependencyObject elemento, bool valor)
    {
        ArgumentNullException.ThrowIfNull(elemento);
        elemento.SetValue(LlegaAlCampoProperty, valor);
    }

    private static void AlCambiar(DependencyObject elemento, DependencyPropertyChangedEventArgs e)
    {
        if (elemento is not ComboBox lista)
        {
            return;
        }

        lista.Loaded -= PasarElNombre;
        if ((bool)e.NewValue)
        {
            lista.Loaded += PasarElNombre;
        }
    }

    private static void PasarElNombre(object sender, RoutedEventArgs e)
    {
        var lista = (ComboBox)sender;
        lista.ApplyTemplate();
        if (lista.Template?.FindName(CampoInterno, lista) is TextBox campo)
        {
            campo.SetBinding(
                AutomationProperties.NameProperty,
                new Binding { Source = lista, Path = new PropertyPath(AutomationProperties.NameProperty) });
        }
    }
}
