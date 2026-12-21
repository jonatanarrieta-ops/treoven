namespace Ledger.Desktop.Respaldos;

public partial class RespaldosPage
{
    public RespaldosPage(RespaldosViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
        Loaded += async (_, _) => await viewModel.CargarAsync();
    }
}
