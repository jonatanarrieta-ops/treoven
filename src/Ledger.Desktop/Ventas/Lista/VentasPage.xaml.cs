using Ledger.Desktop.Common;

namespace Ledger.Desktop.Ventas.Lista;

public partial class VentasPage
{
    public VentasPage(VentasViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
        ElegidaALaVista.Conectar(Lista);
        TeclaDeBusqueda.Conectar(this, Buscador);
        Loaded += async (_, _) => await viewModel.CargarAsync();
    }
}
