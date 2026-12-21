namespace Ledger.Desktop.Compras;

public partial class VentanaNuevaCompra
{
    private readonly NuevaCompraViewModel _viewModel;

    public VentanaNuevaCompra(NuevaCompraViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        viewModel.CerrarSolicitado += (_, guardado) => DialogResult = guardado;
    }

    public async Task<bool> MostrarAsync()
    {
        await _viewModel.CargarAsync();
        Owner = System.Windows.Application.Current.MainWindow;
        return ShowDialog() == true;
    }
}
