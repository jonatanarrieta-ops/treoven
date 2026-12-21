namespace Ledger.Desktop.Compras;

public partial class VentanaDetalleCompra
{
    private readonly DetalleCompraViewModel _viewModel;

    public VentanaDetalleCompra(DetalleCompraViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
    }

    public async Task<bool> MostrarAsync(Guid compraId)
    {
        if (!await _viewModel.CargarAsync(compraId))
        {
            return true;
        }

        Owner = System.Windows.Application.Current.MainWindow;
        ShowDialog();
        return _viewModel.HuboCambios;
    }
}
