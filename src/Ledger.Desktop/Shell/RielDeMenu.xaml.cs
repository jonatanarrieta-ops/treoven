using System.Windows;
using System.Windows.Controls;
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

    // Se atiende la marca y no el clic: un lector de pantalla elige la opción sin hacer clic. También llega aquí la que
    // acaba de marcar el propio menú, que ya es la actual.
    private void AlMarcarOpcion(object sender, RoutedEventArgs e)
    {
        if (((RadioButton)sender).DataContext is OpcionDeMenu { EsActual: false } opcion)
        {
            ((MainWindowViewModel)DataContext).IrA(opcion.Pagina);
        }
    }
}
