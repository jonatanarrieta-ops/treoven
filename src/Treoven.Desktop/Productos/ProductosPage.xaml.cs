using System.Windows;
using Treoven.Desktop.Common;

namespace Treoven.Desktop.Productos;

public partial class ProductosPage
{
    private const double AnchoParaLaUltimaVenta = 560;

    public static readonly DependencyProperty ListaAngostaProperty = DependencyProperty.Register(
        nameof(ListaAngosta), typeof(bool), typeof(ProductosPage), new PropertyMetadata(false));

    public ProductosPage(ProductosViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
        ListaDesdeArriba.Conectar(Lista);
        ElegidaALaVista.Conectar(Lista);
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
}
