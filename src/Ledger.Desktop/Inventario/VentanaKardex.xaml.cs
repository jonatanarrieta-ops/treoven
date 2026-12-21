using Microsoft.Extensions.DependencyInjection;

namespace Ledger.Desktop.Inventario;

public interface IVisorDeInventario
{
    // Devuelve true si se registró algún ajuste y hay que refrescar lo que se estaba viendo.
    Task<bool> AbrirAsync(Guid productoId);
}

public sealed class VisorDeInventario(IServiceProvider servicios) : IVisorDeInventario
{
    public Task<bool> AbrirAsync(Guid productoId) =>
        servicios.GetRequiredService<VentanaKardex>().AbrirAsync(productoId);
}

public partial class VentanaKardex
{
    private readonly KardexViewModel _viewModel;

    public VentanaKardex(KardexViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
    }

    public async Task<bool> AbrirAsync(Guid productoId)
    {
        if (!await _viewModel.CargarAsync(productoId))
        {
            return true;
        }

        Owner = System.Windows.Application.Current.Windows.OfType<System.Windows.Window>().LastOrDefault(v => v.IsActive)
                ?? System.Windows.Application.Current.MainWindow;
        ShowDialog();
        return _viewModel.HuboCambios;
    }
}
