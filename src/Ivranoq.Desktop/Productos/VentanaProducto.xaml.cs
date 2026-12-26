using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Productos;

public partial class VentanaProducto
{
    private readonly ProductoViewModel _viewModel;

    private bool _guardado;

    public VentanaProducto(ProductoViewModel viewModel, IDialogos dialogos)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        viewModel.CerrarSolicitado += (_, guardado) =>
        {
            _guardado = guardado;
            Close();
        };
        ConfirmacionDeCierre.Activar(
            this,
            () => viewModel.AdvertenciaAlCerrar is not null,
            () => dialogos.ConfirmarAsync("Descartar cambios", viewModel.AdvertenciaAlCerrar!, "Descartar"));
        Closed += (_, _) => viewModel.DescartarSiNoSeGuardo();
    }

    public async Task<bool> EditarAsync(Guid? productoId)
    {
        // Si el producto ya no existe, la lista se refresca para que desaparezca.
        if (!await _viewModel.CargarAsync(productoId))
        {
            return true;
        }

        Owner = System.Windows.Application.Current.MainWindow;
        ShowDialog();
        return _guardado;
    }
}
