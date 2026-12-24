using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Ventas.Lista;

public partial class PanelDetalleDeVenta
{
    private Guid? _ventaMostrada;

    // Mientras se presiona el botón del ratón, que es cuando lo presionado recibe el foco.
    private bool _presionando;

    public PanelDetalleDeVenta()
    {
        InitializeComponent();
        Desplazamiento.PreviewMouseDown += (_, _) => _presionando = true;
        Desplazamiento.AddHandler(MouseDownEvent, new MouseButtonEventHandler((_, _) => _presionando = false), handledEventsToo: true);
    }

    // Otra venta se empieza a leer por arriba, no por donde se dejó la anterior. Si es la misma, no se mueve: puede tener
    // un formulario a medias.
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

    // Al recibir el foco, WPF acerca solo el botón, y el borde le cortaría el marco: se acerca el pago entero, con ese margen.
    // Con el ratón no se mueve nada: el botón ya no estaría debajo del puntero al soltarlo y el clic se perdería.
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

    // Al abrirse queda listo para escribir; al cerrarse solo, el foco no se pierde. Se espera a que tenga su tamaño.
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
