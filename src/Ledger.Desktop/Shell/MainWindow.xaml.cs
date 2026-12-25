using Ledger.Desktop.Common;
using Ledger.Desktop.Ventas.Vender;
using Microsoft.Extensions.DependencyInjection;

namespace Ledger.Desktop.Shell;

public partial class MainWindow
{
    private readonly MainWindowViewModel _viewModel;
    private readonly IServiceProvider _servicios;

    public MainWindow(
        MainWindowViewModel viewModel, IServiceProvider servicios, IDialogos dialogos, VenderViewModel vender)
    {
        _viewModel = viewModel;
        _servicios = servicios;
        DataContext = viewModel;
        InitializeComponent();

        Contenido.Navigated += (_, _) => OlvidarPaginasAnteriores();
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainWindowViewModel.PaginaActual))
            {
                MostrarPaginaActual();
            }
        };
        Loaded += (_, _) =>
        {
            // Loaded puede repetirse, por ejemplo al cambiar el tema de Windows, y otra página nueva perdería una venta
            // a medias.
            if (Contenido.Content is null)
            {
                MostrarPaginaActual();
            }
        };
        ConfirmacionDeCierre.Activar(this, dialogos, advertencia: () => vender.AdvertenciaAlCerrar);
    }

    private void MostrarPaginaActual() => Contenido.Navigate(_servicios.GetRequiredService(_viewModel.PaginaActual));

    // El historial del Frame mantendría vivas todas las páginas visitadas.
    private void OlvidarPaginasAnteriores()
    {
        while (Contenido.CanGoBack)
        {
            Contenido.RemoveBackEntry();
        }
    }
}
