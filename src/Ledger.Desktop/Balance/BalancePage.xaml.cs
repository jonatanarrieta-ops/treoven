using System.Windows.Threading;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Balance;

public partial class BalancePage
{
    public BalancePage(BalanceViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();

        // Al guardar, el botón se apaga con el foco puesto, y WPF se lo quita un momento después.
        Guardar.IsEnabledChanged += (_, _) => Dispatcher.InvokeAsync(RecuperarElFoco, DispatcherPriority.Background);
        Loaded += async (_, _) => await viewModel.CargarAsync();
    }

    private void RecuperarElFoco()
    {
        if (FocoPerdido.En(this))
        {
            Guardados.Enfocar();
        }
    }
}
