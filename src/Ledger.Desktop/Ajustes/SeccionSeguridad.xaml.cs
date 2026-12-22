using System.Windows;
using System.Windows.Threading;

namespace Ledger.Desktop.Ajustes;

public partial class SeccionSeguridad
{
    public SeccionSeguridad() => InitializeComponent();

    // Se espera a que el panel termine de mostrarse antes de desplazarse. Al abrir la sección también avisa que se ve,
    // antes de que su enlace lo oculte: por eso se vuelve a mirar.
    private void MostrarCodigoAlAparecer(object sender, DependencyPropertyChangedEventArgs e) =>
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            if (PanelCodigoNuevo.IsVisible)
            {
                PanelCodigoNuevo.BringIntoView();
            }
        });
}
