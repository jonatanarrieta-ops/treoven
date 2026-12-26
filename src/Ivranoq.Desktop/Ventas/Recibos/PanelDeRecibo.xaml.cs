using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Data;

namespace Ivranoq.Desktop.Ventas.Recibos;

public partial class PanelDeRecibo
{
    public static readonly DependencyProperty CopiarAparteProperty =
        DependencyProperty.Register(nameof(CopiarAparte), typeof(bool), typeof(PanelDeRecibo));

    public PanelDeRecibo() => InitializeComponent();

    public bool CopiarAparte
    {
        get => (bool)GetValue(CopiarAparteProperty);
        set => SetValue(CopiarAparteProperty, value);
    }

    // El foco sigue en el botón, y sin este aviso un lector de pantalla no diría en qué terminó.
    private void AlCambiarElMensaje(object? sender, DataTransferEventArgs e) =>
        UIElementAutomationPeer.FromElement((UIElement)e.TargetObject)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
}
