namespace Ledger.Desktop.Gastos;

public partial class GastosPage
{
    public GastosPage(GastosViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
        Loaded += async (_, _) => await viewModel.CargarAsync();
    }
}
