using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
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
        ((INotifyCollectionChanged)Lista.Items).CollectionChanged += AlCambiarLasFilas;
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

    // La lista guarda la posición aunque cambien sus filas: al filtrar abriría por la mitad.
    private void AlCambiarLasFilas(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            Desplazamiento(Lista)?.ScrollToTop();
        }
    }

    // Es de la plantilla de la lista, así que no tiene nombre aquí. Nulo mientras la lista no se ha dibujado.
    private static ScrollViewer? Desplazamiento(DependencyObject elemento) =>
        elemento as ScrollViewer
        ?? (VisualTreeHelper.GetChildrenCount(elemento) > 0 ? Desplazamiento(VisualTreeHelper.GetChild(elemento, 0)) : null);

    // El producto elegido sigue a la vista después de filtrar o recargar.
    private void AlCambiarLaEleccion(object sender, SelectionChangedEventArgs e)
    {
        if (Lista.SelectedItem is { } elegido)
        {
            Lista.ScrollIntoView(elegido);
        }
    }
}
