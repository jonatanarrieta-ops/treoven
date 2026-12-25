using System.Windows;
using System.Windows.Input;

namespace Ledger.Desktop.Shell;

public partial class RielDeMenu
{
    public RielDeMenu() => InitializeComponent();

    // El ScrollViewer se queda con las flechas aunque no haya nada que desplazar, y por eso se atienden antes que él.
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

    // Se usa Click y no Checked, porque en una página interior la opción ya está marcada y tocarla debe volver a la suya.
    private void AlElegirOpcion(object sender, RoutedEventArgs e)
    {
        var opcion = (OpcionDeMenu)((FrameworkElement)sender).DataContext;
        ((MainWindowViewModel)DataContext).IrA(opcion.Pagina);
    }
}
