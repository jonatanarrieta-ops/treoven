using System.Globalization;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Data;

namespace Ivranoq.Desktop.Common;

public partial class SelectorDePeriodo
{
    public static readonly DependencyProperty ALaIzquierdaProperty =
        DependencyProperty.Register(nameof(ALaIzquierda), typeof(UIElement), typeof(SelectorDePeriodo));

    public SelectorDePeriodo() => InitializeComponent();

    public UIElement? ALaIzquierda
    {
        get => (UIElement?)GetValue(ALaIzquierdaProperty);
        set => SetValue(ALaIzquierdaProperty, value);
    }

    private void AlNoEntenderLaFecha(object? sender, DatePickerDateValidationErrorEventArgs e) =>
        ((PeriodoElegido)DataContext).AvisarFechaNoEntendida();

    private void AlCambiarLaAdvertencia(object? sender, DataTransferEventArgs e)
    {
        var aviso = (TextBlock)e.TargetObject;
        if (aviso.Text.Length == 0)
        {
            return;
        }

        UIElementAutomationPeer.CreatePeerForElement(aviso).RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);

        // DatePicker vuelve a la fecha anterior, pero deja escrita la rechazada.
        Dispatcher.InvokeAsync(() =>
        {
            Reescribir(FechaDesde);
            Reescribir(FechaHasta);
        });
    }

    private static void Reescribir(DatePicker campo) =>
        campo.SetCurrentValue(DatePicker.TextProperty, campo.SelectedDate?.ToString("d", CultureInfo.CurrentCulture) ?? string.Empty);
}
