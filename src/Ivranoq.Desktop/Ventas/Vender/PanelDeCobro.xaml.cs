using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Ivranoq.Desktop.Ventas.Vender;

public partial class PanelDeCobro
{
    public PanelDeCobro() => InitializeComponent();

    // El campo de fecha solo toma lo escrito al perder el foco, y F12 no lo mueve.
    public bool EscribiendoLaFecha => CampoFecha.IsKeyboardFocusWithin;

    private void AlNoEntenderLaFecha(object? sender, DatePickerDateValidationErrorEventArgs e) =>
        ((CobroViewModel)DataContext).AvisarFechaNoEntendida();

    // En una ventana baja, las opciones se abren por debajo de lo que se ve. Se espera a que tengan su tamaño.
    private void AlMostrarMasOpciones(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            Dispatcher.InvokeAsync(((FrameworkElement)sender).BringIntoView, DispatcherPriority.Loaded);
        }
    }
}
