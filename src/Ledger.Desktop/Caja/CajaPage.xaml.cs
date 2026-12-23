using System.ComponentModel;
using System.Windows.Threading;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Caja;

public partial class CajaPage
{
    private readonly CajaViewModel _viewModel;

    public CajaPage(CajaViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        CursorEnCampo.SeleccionarAlLlegarConTab(this);
        viewModel.BasePorCorregir += (_, _) => CursorEnCampo.Llevar(Base);
        viewModel.PropertyChanged += AlCambiarDeVista;
        Loaded += async (_, _) => await viewModel.CargarAsync();
    }

    protected override Task RevisarElDiaAsync() => _viewModel.RevisarElDiaAsync();

    // Con la vista se va el botón que tenía el foco. Se espera a que la nueva esté dibujada y a que WPF
    // note que ese botón ya no se ve, que lo hace con prioridad Input.
    private void AlCambiarDeVista(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CajaViewModel.Vista))
        {
            Dispatcher.InvokeAsync(RecuperarElFoco, DispatcherPriority.Background);
        }
    }

    private void RecuperarElFoco()
    {
        if (!FocoPerdido.En(this))
        {
            return;
        }

        switch (_viewModel.Vista)
        {
            case VistaDeCaja.Abierta:
                Abierta.Enfocar();
                break;
            case VistaDeCaja.SinAbrir:
                CursorEnCampo.Llevar(Base);
                break;
            case VistaDeCaja.SinCerrar:
                CerrarLaPendiente.Focus();
                break;
            case VistaDeCaja.Cerrada:
                Reabrir.Focus();
                break;
        }
    }
}
