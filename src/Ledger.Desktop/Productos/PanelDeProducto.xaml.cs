using System.Windows;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Productos;

public partial class PanelDeProducto
{
    public PanelDeProducto() => InitializeComponent();

    private void AlTocarLaFoto(object sender, RoutedEventArgs e)
    {
        var ficha = (FichaDeProductoViewModel)DataContext;
        VentanaImagen.Mostrar(ficha.RutaImagen, ficha.Producto?.Producto.Nombre);
    }
}
