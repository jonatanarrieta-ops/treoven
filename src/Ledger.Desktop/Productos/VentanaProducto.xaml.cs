namespace Ledger.Desktop.Productos;

public partial class VentanaProducto
{
    private readonly ProductoViewModel _viewModel;

    public VentanaProducto(ProductoViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        viewModel.CerrarSolicitado += (_, guardado) => DialogResult = guardado;
        Closed += (_, _) => viewModel.DescartarSiNoSeGuardo();
    }

    public async Task<bool> EditarAsync(Guid? productoId)
    {
        // Si el producto ya no existe, la lista se refresca para que desaparezca.
        if (!await _viewModel.CargarAsync(productoId))
        {
            return true;
        }

        Owner = System.Windows.Application.Current.MainWindow;
        return ShowDialog() == true;
    }
}
