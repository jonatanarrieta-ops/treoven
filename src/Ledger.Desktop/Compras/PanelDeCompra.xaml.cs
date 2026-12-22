using System.Windows;
using System.Windows.Data;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Compras;

public partial class PanelDeCompra
{
    private Guid? _compraMostrada;

    public PanelDeCompra() => InitializeComponent();

    // Otra compra se empieza a leer por arriba, no por donde se dejó la anterior.
    private void AlMostrarCompra(object? sender, DataTransferEventArgs e)
    {
        var compra = ((DetalleCompraViewModel)DataContext).Compra?.Id;
        if (compra != _compraMostrada)
        {
            _compraMostrada = compra;
            Desplazamiento.ScrollToTop();
        }
    }

    private void AlTocarLaFoto(object sender, RoutedEventArgs e)
    {
        var linea = (LineaComprada)((FrameworkElement)sender).DataContext;
        VentanaImagen.Mostrar(linea.RutaImagen, linea.Linea.Producto);
    }
}
