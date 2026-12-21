namespace Ledger.Desktop.Compras;

public partial class ComprasPage
{
    public ComprasPage(ComprasViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
        Loaded += async (_, _) => await viewModel.CargarAsync();
    }
}
