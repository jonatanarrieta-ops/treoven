using System.Windows.Input;

namespace Ledger.Desktop.Ventas;

public partial class RealizarVentaPage
{
    public RealizarVentaPage(RealizarVentaViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
        viewModel.VentaRegistrada += (_, _) => PanelPago.ScrollToTop();
        Loaded += async (_, _) =>
        {
            await viewModel.CargarAsync();
            Buscador.Focus();
        };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.F2)
            {
                Buscador.Focus();
                e.Handled = true;
            }
        };
    }
}
