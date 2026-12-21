namespace Ledger.Desktop.Productos;

public partial class ProductosPage
{
    public ProductosPage(ProductosViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
        Loaded += async (_, _) => await viewModel.CargarAsync();
    }
}
