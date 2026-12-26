using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using Treoven.Desktop.Common;

namespace Treoven.Desktop.Ajustes;

public partial class SeccionListas
{
    private (Guid Fila, Type Control)? _usado;

    public SeccionListas() => InitializeComponent();

    private void AlCambiar(object sender, RoutedEventArgs e) => _usado = Cual((ToggleButton)sender);

    // Al releer la lista el control es otro. Se espera a que Windows suelte el foco del que ya no está.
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
