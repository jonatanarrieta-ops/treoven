using System.ComponentModel;
using System.Windows.Threading;

namespace Ledger.Desktop.Configuracion;

public partial class ConfiguracionPage
{
    public ConfiguracionPage(ConfiguracionViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
        Loaded += async (_, _) => await viewModel.CargarAsync();
        viewModel.PropertyChanged += MostrarCodigoNuevoAlAparecer;
    }

    private void MostrarCodigoNuevoAlAparecer(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ConfiguracionViewModel.HayCodigoNuevo)
            && sender is ConfiguracionViewModel { HayCodigoNuevo: true })
        {
            // Se espera a que el panel termine de mostrarse antes de desplazarse.
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => PanelCodigoNuevo.BringIntoView());
        }
    }
}
