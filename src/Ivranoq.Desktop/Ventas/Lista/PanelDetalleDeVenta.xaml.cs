using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Ventas.Lista;

public partial class PanelDetalleDeVenta
{
    private Guid? _ventaMostrada;

    // Es verdadero mientras se presiona el botón del ratón, que es cuando el control presionado recibe el foco.
    private bool _presionando;

    public PanelDetalleDeVenta()
    {
        InitializeComponent();
        Desplazamiento.PreviewMouseDown += (_, _) => _presionando = true;
        Desplazamiento.AddHandler(MouseDownEvent, new MouseButtonEventHandler((_, _) => _presionando = false), handledEventsToo: true);
    }

    private void AlMostrarVenta(object? sender, DataTransferEventArgs e)
    {
        var venta = ((DetalleVentaViewModel)DataContext).Venta?.Id;
        if (venta != _ventaMostrada)
        {
            _ventaMostrada = venta;
            Desplazamiento.ScrollToTop();
        }
    }

    private void AlTocarLaFoto(object sender, RoutedEventArgs e)
    {
        var linea = (LineaConImagen)((FrameworkElement)sender).DataContext;
        VentanaImagen.Mostrar(linea.RutaImagen, linea.Linea.Producto);
    }

    // Al recibir el foco, WPF acerca solo el botón y el borde le cortaría el marco. Se acerca el pago entero, con ese margen.
    // Con el ratón no se mueve nada, porque el botón ya no estaría debajo del puntero al soltarlo y el clic se perdería.
    private void AlAcercarUnPago(object sender, RequestBringIntoViewEventArgs e)
    {
        const double Marco = 8;
        var pago = (FrameworkElement)sender;
        if (e.TargetObject == pago)
        {
            return;
        }

        e.Handled = true;
        if (!_presionando)
        {
            var conMarco = new Rect(pago.RenderSize);
            conMarco.Inflate(0, Marco);
            pago.BringIntoView(conMarco);
        }
    }

    // Se espera a que el formulario tenga su tamaño.
    private void AlMostrarFormulario(object sender, DependencyPropertyChangedEventArgs e)
    {
        var formulario = (FrameworkElement)sender;
        bool abierto = e.NewValue is true;
        Dispatcher.InvokeAsync(
            () =>
            {
                if (abierto)
                {
                    formulario.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
                }
                else if (formulario.IsKeyboardFocusWithin || FocoPerdido.En(this))
                {
                    Acciones.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
                }
            },
            DispatcherPriority.Loaded);
    }
}
