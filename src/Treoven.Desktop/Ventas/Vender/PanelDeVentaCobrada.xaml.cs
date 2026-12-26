using System.Windows;
using System.Windows.Automation.Peers;

namespace Treoven.Desktop.Ventas.Vender;

public partial class PanelDeVentaCobrada
{
    public PanelDeVentaCobrada() => InitializeComponent();

    // El foco vuelve al buscador, y sin este aviso un lector de pantalla no diría que la venta quedó cobrada.
    private void AlMostrarLoCobrado(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            UIElementAutomationPeer.CreatePeerForElement((UIElement)sender).RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
    }
}
