using System.Windows.Controls;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Ventas.Lista;

public partial class VentasPage
{
    public VentasPage(VentasViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
        TeclaDeBusqueda.Conectar(this, Buscador);
        Loaded += async (_, _) => await viewModel.CargarAsync();
    }

    // Al recargar, la lista vuelve arriba: la venta elegida tiene que seguir a la vista.
    private void AlCambiarLaEleccion(object sender, SelectionChangedEventArgs e)
    {
        if (Lista.SelectedItem is { } elegida)
        {
            Lista.ScrollIntoView(elegida);
        }
    }
}
