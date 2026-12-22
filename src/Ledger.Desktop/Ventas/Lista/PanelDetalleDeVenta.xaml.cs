using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Ventas.Lista;

public partial class PanelDetalleDeVenta
{
    private Guid? _ventaMostrada;

    public PanelDetalleDeVenta() => InitializeComponent();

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

    // Al abrirse queda a la vista y listo para escribir; al cerrarse solo, el foco no se pierde. Se espera a que tenga su
    // tamaño.
    private void AlMostrarFormulario(object sender, DependencyPropertyChangedEventArgs e)
    {
        var formulario = (FrameworkElement)sender;
        bool abierto = e.NewValue is true;
        Dispatcher.InvokeAsync(
            () =>
            {
                if (abierto)
                {
                    // En este orden: recibir el foco trae a la vista solo el campo, y vale lo último que se pide.
                    formulario.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
                    formulario.BringIntoView();
                }
                else if (Keyboard.FocusedElement is null or Window)
                {
                    Acciones.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
                }
            },
            DispatcherPriority.Loaded);
    }
}
