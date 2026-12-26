using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using Wpf.Ui.Controls;
using PasswordBox = Wpf.Ui.Controls.PasswordBox;
using TextBox = Wpf.Ui.Controls.TextBox;

namespace Treoven.Desktop.Common;

// WPF y WPF-UI dejan sin nombre los campos y botones que ponen dentro de estos controles, y un lector de pantalla no diría
// qué se está llenando ni qué hace cada botón.
public static class NombresInternos
{
    public static readonly DependencyProperty SeLeenProperty = DependencyProperty.RegisterAttached(
        "SeLeen", typeof(bool), typeof(NombresInternos), new PropertyMetadata(false, AlCambiar));

    public static bool GetSeLeen(DependencyObject elemento)
    {
        ArgumentNullException.ThrowIfNull(elemento);
        return (bool)elemento.GetValue(SeLeenProperty);
    }

    public static void SetSeLeen(DependencyObject elemento, bool valor)
    {
        ArgumentNullException.ThrowIfNull(elemento);
        elemento.SetValue(SeLeenProperty, valor);
    }

    private static void AlCambiar(DependencyObject elemento, DependencyPropertyChangedEventArgs e)
    {
        if (elemento is not Control control)
        {
            return;
        }

        control.Loaded -= PonerNombres;
        if ((bool)e.NewValue)
        {
            control.Loaded += PonerNombres;
        }
    }

    private static void PonerNombres(object sender, RoutedEventArgs e)
    {
        var control = (Control)sender;
        control.ApplyTemplate();
        switch (control)
        {
            case ComboBox:
                Nombrar(control, "PART_EditableTextBox", "{0}");
                break;
            case DatePicker:
                Nombrar(control, "PART_TextBox", "{0}");
                Nombrar(control, "PART_Button", "{0}: abrir el calendario");
                var calendario = (Parte(control, "PART_Popup") as Popup)?.Child;
                Nombrar(control, calendario, "{0}");
                calendario?.SetValue(SeLeenProperty, true);
                break;
            case Calendar when Parte(control, "PART_CalendarItem") is Control mes:
                mes.ApplyTemplate();
                Parte(mes, "PART_PreviousButton")?.SetValue(AutomationProperties.NameProperty, "Anterior");
                Parte(mes, "PART_NextButton")?.SetValue(AutomationProperties.NameProperty, "Siguiente");
                break;
            case PasswordBox:
                Nombrar(control, "RevealButton", "{0}: mostrar lo escrito");
                Nombrar(control, "ClearButton", "{0}: borrar lo escrito");
                break;
            case TextBox:
                Nombrar(control, "ClearButton", "{0}: borrar lo escrito");
                break;
            case InfoBar:
                Parte(control, "CloseButton")?.SetValue(AutomationProperties.NameProperty, "Cerrar el aviso");
                break;
        }
    }

    private static DependencyObject? Parte(Control control, string parte) =>
        control.Template?.FindName(parte, control) as DependencyObject;

    private static void Nombrar(Control control, string parte, string formato) => Nombrar(control, Parte(control, parte), formato);

    private static void Nombrar(Control control, DependencyObject? parte, string formato)
    {
        if (parte is not null)
        {
            BindingOperations.SetBinding(
                parte,
                AutomationProperties.NameProperty,
                new Binding { Source = control, Path = new PropertyPath(AutomationProperties.NameProperty), StringFormat = formato });
        }
    }
}
