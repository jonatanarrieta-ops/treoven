using System.Windows;
using System.Windows.Controls;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Productos;

public partial class ProductosPage
{
    // Por debajo de este ancho, con la última venta a la vista, al nombre no le queda sitio.
    private const double AnchoParaLaUltimaVenta = 560;

    public static readonly DependencyProperty ListaAngostaProperty = DependencyProperty.Register(
        nameof(ListaAngosta), typeof(bool), typeof(ProductosPage), new PropertyMetadata(false));

    public ProductosPage(ProductosViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
        ListaDesdeArriba.Conectar(Lista);
        TeclaDeBusqueda.Conectar(this, Buscador);
        Loaded += async (_, _) => await viewModel.CargarAsync();
    }

    public bool ListaAngosta
    {
        get => (bool)GetValue(ListaAngostaProperty);
        set => SetValue(ListaAngostaProperty, value);
    }

    private void AlCambiarElAncho(object sender, SizeChangedEventArgs e) =>
        ListaAngosta = e.NewSize.Width < AnchoParaLaUltimaVenta;

    // El producto elegido sigue a la vista después de filtrar o recargar.
    private void AlCambiarLaEleccion(object sender, SelectionChangedEventArgs e)
    {
        if (Lista.SelectedItem is { } elegido)
        {
            Lista.ScrollIntoView(elegido);
        }
    }
}
