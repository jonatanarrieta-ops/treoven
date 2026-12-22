using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Compras;

public partial class ComprasPage
{
    public ComprasPage(ComprasViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
        ListaDesdeArriba.Conectar(Lista);
        TeclaDeBusqueda.Conectar(this, Buscador);
        ((INotifyCollectionChanged)Lista.Items).CollectionChanged += AlRecargar;
        Loaded += async (_, _) => await viewModel.CargarAsync();
    }

    // La compra elegida sigue a la vista después de filtrar o recargar.
    private void AlCambiarLaEleccion(object sender, SelectionChangedEventArgs e)
    {
        if (Lista.SelectedItem is { } elegida)
        {
            Lista.ScrollIntoView(elegida);
        }
    }

    // Al anular desaparece el botón que tenía el foco: sigue en la lista o, si quedó vacía, en el buscador. Se espera a que
    // las filas estén dibujadas.
    private void AlRecargar(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            Dispatcher.InvokeAsync(RecuperarElFoco, DispatcherPriority.Input);
        }
    }

    private void RecuperarElFoco()
    {
        if (Keyboard.FocusedElement is not (null or Window))
        {
            return;
        }

        if (Lista.Items.Count == 0)
        {
            Buscador.Focus();
            return;
        }

        var fila = Lista.ItemContainerGenerator.ContainerFromItem(Lista.SelectedItem ?? Lista.Items[0]) as UIElement;
        (fila ?? Lista).Focus();
    }
}
