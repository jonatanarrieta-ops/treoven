using System.Windows;
using System.Windows.Threading;
using Treoven.Desktop.Common;

namespace Treoven.Desktop.Caja;

public partial class DiasDeCajaPage
{
    private readonly DiasDeCajaViewModel _viewModel;

    public DiasDeCajaPage(DiasDeCajaViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        ListaDesdeArriba.Conectar(Lista);
        ElegidaALaVista.Conectar(Lista);
        Loaded += async (_, _) =>
        {
            await viewModel.CargarAsync();

            // El botón que trajo hasta aquí tenía el foco y se fue con su página.
            await RecuperarElFocoAsync();
        };
    }

    protected override async Task RevisarElDiaAsync()
    {
        if (await _viewModel.RevisarElDiaAsync())
        {
            await RecuperarElFocoAsync();
        }
    }

    // Se espera a que las filas estén dibujadas.
    private async Task RecuperarElFocoAsync() =>
        await Dispatcher.InvokeAsync(RecuperarElFoco, DispatcherPriority.Background);

    // Si se va la fila que tenía el foco, WPF se lo deja a la lista entera.
    private void RecuperarElFoco()
    {
        if (FocoPerdido.En(this) || Lista.IsKeyboardFocused)
        {
            var fila = Lista.SelectedItem is { } elegido
                ? Lista.ItemContainerGenerator.ContainerFromItem(elegido) as UIElement
                : null;
            (fila ?? Volver).Focus();
        }
    }
}
