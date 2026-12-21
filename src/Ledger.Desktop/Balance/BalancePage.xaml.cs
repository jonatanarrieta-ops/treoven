namespace Ledger.Desktop.Balance;

public partial class BalancePage
{
    public BalancePage(BalanceViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
        Loaded += async (_, _) => await viewModel.CargarAsync();
    }
}
