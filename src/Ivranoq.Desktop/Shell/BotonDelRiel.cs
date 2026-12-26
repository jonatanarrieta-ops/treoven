using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Ivranoq.Desktop.Shell;

// Con un lector de pantalla, elegir la opción ya marcada también debe contar como clic, para salir de una página interior.
public sealed class BotonDelRiel : RadioButton
{
    protected override AutomationPeer OnCreateAutomationPeer() => new Automatizacion(this);

    private sealed class Automatizacion(BotonDelRiel opcion) : RadioButtonAutomationPeer(opcion), ISelectionItemProvider
    {
        void ISelectionItemProvider.Select()
        {
            if (!IsEnabled())
            {
                throw new ElementNotEnabledException();
            }

            // Como en los botones de WPF: salir de la página puede preguntar, y esta llamada tiene que terminar antes.
            var boton = (BotonDelRiel)Owner;
            boton.Dispatcher.InvokeAsync(boton.OnClick, DispatcherPriority.Input);
        }
    }
}
