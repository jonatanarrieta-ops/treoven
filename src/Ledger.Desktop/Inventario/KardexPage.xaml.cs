using Ledger.Desktop.Common;

namespace Ledger.Desktop.Inventario;

public partial class KardexPage
{
    public KardexPage(KardexViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
        ListaDesdeArriba.Conectar(Lista);
        Loaded += async (_, _) =>
        {
            await viewModel.CargarAsync();
            if (IsLoaded && viewModel.VieneAAjustar)
            {
                Unidades.Focus();
            }
        };
        Unloaded += (_, _) => viewModel.AlSalir();
    }
}
