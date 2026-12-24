using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Data;

namespace Ledger.Desktop.Ventas.Recibos;

public partial class PanelDeRecibo
{
    public static readonly DependencyProperty CopiarAparteProperty =
        DependencyProperty.Register(nameof(CopiarAparte), typeof(bool), typeof(PanelDeRecibo));

    public PanelDeRecibo() => InitializeComponent();

    // Donde los tres botones no caben en un renglón: el de copiar va en el suyo y los otros dos, debajo.
    public bool CopiarAparte
    {
        get => (bool)GetValue(CopiarAparteProperty);
        set => SetValue(CopiarAparteProperty, value);
    }

    // El foco sigue en el botón: sin este aviso, un lector de pantalla no diría en qué terminó.
    private void AlCambiarElMensaje(object? sender, DataTransferEventArgs e) =>
        UIElementAutomationPeer.FromElement((UIElement)e.TargetObject)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
}
