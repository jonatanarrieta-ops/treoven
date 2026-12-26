using System.Windows;
using System.Windows.Threading;

namespace Treoven.Desktop.Ajustes;

public partial class SeccionSeguridad
{
    public SeccionSeguridad() => InitializeComponent();

    // Al abrir la sección, el panel también avisa que se ve antes de que su enlace lo oculte. Por eso se vuelve a mirar.
    private void MostrarCodigoAlAparecer(object sender, DependencyPropertyChangedEventArgs e) =>
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            if (PanelCodigoNuevo.IsVisible)
            {
                PanelCodigoNuevo.BringIntoView();
            }
        });
}
