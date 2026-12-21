namespace Ledger.Desktop.Ventas;

public partial class VerVentasPage
{
    public VerVentasPage(VerVentasViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
        Loaded += async (_, _) => await viewModel.CargarAsync();
    }
}
