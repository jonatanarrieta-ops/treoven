using System.Windows.Input;
using System.Windows.Threading;
using Ivranoq.Application.Configuracion;
using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Asistente;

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

        // Al terminar, el asistente se cierra mientras guarda, y ese cierre no se debe cancelar.
        Closing += (_, e) => e.Cancel = viewModel.Guardando && DialogResult != true;
        ConfirmacionDeCierre.Activar(
            this, dialogos, () => DialogResult != true, () => viewModel.AdvertenciaAlCerrar);
    }

    public async Task<bool> CompletarAsync(EstadoDelAsistente estado)
    {
        await _viewModel.InicializarAsync(estado);
        return ShowDialog() == true;
    }

    // El paso nuevo no puede recibir el teclado antes de verse.
    private void EmpezarElPaso() =>
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            Desplazamiento.ScrollToTop();
            Contenido.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        });

    // El aviso sale debajo de las paletas y no se vería sin desplazarse.
    private void MostrarElAvisoDeColores() =>
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            if (_viewModel.Colores.Aviso.EstaVisible)
            {
                Desplazamiento.ScrollToEnd();
            }
        });
}
