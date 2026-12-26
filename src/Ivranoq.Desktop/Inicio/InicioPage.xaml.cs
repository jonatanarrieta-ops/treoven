using System.Windows;
using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Inicio;

public partial class InicioPage
{
    // Con menos ancho, una cifra de cientos de millones con su signo ya no cabe en la cuarta parte.
    private const double AnchoParaCuatroCifras = 880;

    public InicioPage(InicioViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
        SizeChanged += AlCambiarElTamano;
        VolverALaPagina.Conectar(this, viewModel.RevisarElDiaAsync);
        Loaded += async (_, _) => await viewModel.CargarAsync();
    }

    private void AlCambiarElTamano(object sender, SizeChangedEventArgs e) =>
        Cifras.Columns = e.NewSize.Width < AnchoParaCuatroCifras ? 2 : 4;
}
