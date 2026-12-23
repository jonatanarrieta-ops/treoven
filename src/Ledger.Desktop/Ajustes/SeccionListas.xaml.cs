using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Ajustes;

public partial class SeccionListas
{
    private (Guid Fila, Type Control)? _usado;

    public SeccionListas() => InitializeComponent();

    // La casilla o el interruptor de una fila.
    private void AlCambiar(object sender, RoutedEventArgs e) => _usado = Cual((ToggleButton)sender);

    // Después de cambiarlo, la lista se vuelve a leer y el control es otro: el foco pasa al nuevo. Se espera a que Windows
    // lo suelte del que ya no está.
    private void AlAparecer(object sender, RoutedEventArgs e)
    {
        var control = (ToggleButton)sender;
        if (_usado is not null && Cual(control) == _usado)
        {
            _usado = null;
            Dispatcher.InvokeAsync(() => FocoPerdido.En(this) && control.Focus(), DispatcherPriority.Background);
        }
    }

    private static (Guid Fila, Type Control)? Cual(ToggleButton control) =>
        control.DataContext is FilaDeLista fila ? (fila.Id, control.GetType()) : null;
}
