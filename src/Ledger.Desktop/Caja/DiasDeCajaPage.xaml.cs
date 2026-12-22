using System.Windows;
using System.Windows.Threading;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Caja;

public partial class DiasDeCajaPage
{
    public DiasDeCajaPage(DiasDeCajaViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
        ListaDesdeArriba.Conectar(Lista);
        ElegidaALaVista.Conectar(Lista);
        Loaded += async (_, _) =>
        {
            await viewModel.CargarAsync();

            // El botón que trajo hasta aquí se fue con su página. Se espera a que las filas estén dibujadas.
            await Dispatcher.InvokeAsync(RecuperarElFoco, DispatcherPriority.Background);
        };
    }

    private void RecuperarElFoco()
    {
        if (FocoPerdido.En(this))
        {
            var fila = Lista.SelectedItem is { } elegido
                ? Lista.ItemContainerGenerator.ContainerFromItem(elegido) as UIElement
                : null;
            (fila ?? Volver).Focus();
        }
    }
}
