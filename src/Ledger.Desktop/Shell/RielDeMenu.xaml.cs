using System.Windows;
using System.Windows.Input;

namespace Ledger.Desktop.Shell;

// El menú lateral: el emblema del negocio, las opciones y, fijo abajo, Ajustes.
public partial class RielDeMenu
{
    public RielDeMenu() => InitializeComponent();

    // El ScrollViewer se queda con las flechas aunque no haya nada que desplazar: aquí se atienden antes que él.
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Key is Key.Up or Key.Down && e.OriginalSource is UIElement opcion)
        {
            var direccion = e.Key == Key.Up ? FocusNavigationDirection.Up : FocusNavigationDirection.Down;
            opcion.MoveFocus(new TraversalRequest(direccion));
            e.Handled = true;
        }
    }

    // Se atiende el clic y no la marca: la opción ya está marcada en las páginas interiores, y tocarla vuelve a la suya.
    private void AlElegirOpcion(object sender, RoutedEventArgs e)
    {
        var opcion = (OpcionDeMenu)((FrameworkElement)sender).DataContext;
        ((MainWindowViewModel)DataContext).IrA(opcion.Pagina);
    }
}
