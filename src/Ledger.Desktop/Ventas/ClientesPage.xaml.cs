namespace Ledger.Desktop.Ventas;

public partial class ClientesPage
{
    public ClientesPage(ClientesViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
        Loaded += async (_, _) => await viewModel.CargarAsync();
    }
}
