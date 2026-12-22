using System.Windows.Input;
using System.Windows.Threading;
using Ledger.Application.Configuracion;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Asistente;

public partial class VentanaAsistente
{
    private readonly AsistenteViewModel _viewModel;

    public VentanaAsistente(AsistenteViewModel viewModel, IDialogos dialogos)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();

        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(AsistenteViewModel.Paso))
            {
                EmpezarElPaso();
            }
        };
        viewModel.Colores.Aviso.PropertyChanged += (_, _) => MostrarElAvisoDeColores();
        viewModel.Terminado += (_, _) => DialogResult = true;
        Loaded += (_, _) => EmpezarElPaso();

        // A medio guardar no se cierra ni se pregunta; al terminar, el propio asistente cierra mientras guarda.
        Closing += (_, e) => e.Cancel = viewModel.Guardando && DialogResult != true;
        ConfirmacionDeCierre.Activar(
            this, dialogos, () => DialogResult != true, () => viewModel.AdvertenciaAlCerrar);
    }

    // Devuelve false si se cerró antes de terminar.
    public async Task<bool> CompletarAsync(EstadoDelAsistente estado)
    {
        await _viewModel.InicializarAsync(estado);
        return ShowDialog() == true;
    }

    // Se espera a que el paso nuevo ya se vea: antes no puede recibir el teclado.
    private void EmpezarElPaso() =>
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            Desplazamiento.ScrollToTop();
            Contenido.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        });

    // Sale debajo de las paletas, donde ya no cabe: sin desplazarse, un error no se vería.
    private void MostrarElAvisoDeColores() =>
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            if (_viewModel.Colores.Aviso.EstaVisible)
            {
                Desplazamiento.ScrollToEnd();
            }
        });
}
