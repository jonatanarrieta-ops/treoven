using System.Windows;
using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Productos;

public partial class PanelDeProducto
{
    public PanelDeProducto() => InitializeComponent();

    private void AlTocarLaFoto(object sender, RoutedEventArgs e)
    {
        var ficha = (FichaDeProductoViewModel)DataContext;
        VentanaImagen.Mostrar(ficha.RutaImagen, ficha.Producto?.Producto.Nombre);
    }
}
