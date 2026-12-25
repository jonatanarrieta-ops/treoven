using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;

namespace Ledger.Desktop.Shell;

// Con un lector de pantalla, elegir la opción ya marcada también debe contar como clic, para salir de una página interior.
public sealed class BotonDelRiel : RadioButton
{
    protected override AutomationPeer OnCreateAutomationPeer() => new Automatizacion(this);

    private sealed class Automatizacion(BotonDelRiel boton) : RadioButtonAutomationPeer(boton), ISelectionItemProvider
    {
        void ISelectionItemProvider.Select()
        {
            if (!IsEnabled())
            {
                throw new ElementNotEnabledException();
            }

            ((BotonDelRiel)Owner).OnClick();
        }
    }
}
