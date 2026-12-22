using System.Windows;

namespace Ledger.Desktop.Inicio;

public partial class InicioPage
{
    // Con menos ancho, una cifra de cientos de millones y su signo ya no caben en la cuarta parte.
    private const double AnchoParaCuatroCifras = 880;

    public InicioPage(InicioViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
        SizeChanged += AlCambiarElTamano;
        Loaded += async (_, _) => await viewModel.CargarAsync();
    }

    private void AlCambiarElTamano(object sender, SizeChangedEventArgs e) =>
        Cifras.Columns = e.NewSize.Width < AnchoParaCuatroCifras ? 2 : 4;
}
