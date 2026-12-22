using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;

namespace Ledger.Desktop.Shell;

// Una opción del menú. Para un lector de pantalla, elegirla es lo mismo que hacer clic, también si ya está marcada: desde
// una página interior, así se vuelve a la suya.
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
