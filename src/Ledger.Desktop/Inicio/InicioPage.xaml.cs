namespace Ledger.Desktop.Inicio;

public partial class InicioPage
{
    public InicioPage(InicioViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
        Loaded += async (_, _) => await viewModel.CargarAsync();
    }
}
