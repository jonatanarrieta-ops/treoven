using System.ComponentModel;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using Treoven.Desktop.Common;
using Treoven.Desktop.Ventas.Vender;

namespace Treoven.Desktop.Shell;

public partial class MainWindow
{
    private readonly MainWindowViewModel _viewModel;
    private readonly IServiceProvider _servicios;
    private readonly BloqueoDelPrograma _bloqueo;
    private IInputElement? _focoAntesDelBloqueo;

    public MainWindow(
        MainWindowViewModel viewModel, IServiceProvider servicios, IDialogos dialogos, VenderViewModel vender,
        BloqueoDelPrograma bloqueo)
    {
        _viewModel = viewModel;
        _servicios = servicios;
        _bloqueo = bloqueo;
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
        bloqueo.PropertyChanged += AlCambiarElBloqueo;
        viewModel.AdvertenciaDeLaPagina = () => AdvertenciaDeLaPagina;
        ConfirmacionDeCierre.Activar(this, dialogos, advertencia: () => Unir(vender.AdvertenciaAlCerrar, AdvertenciaDeLaPagina));
    }

    private string? AdvertenciaDeLaPagina =>
        ((Contenido.Content as FrameworkElement)?.DataContext as IAvisaAlSalir)?.AdvertenciaAlSalir;

    // Va antes que ConfirmacionDeCierre, que no pregunta si el cierre ya está cancelado.
    protected override void OnClosing(CancelEventArgs e)
    {
        e.Cancel |= _bloqueo.EstaActivo;
        base.OnClosing(e);
    }

    // Las páginas escuchan F12 y las demás teclas en la ventana, aunque su contenido esté deshabilitado.
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        e.Handled |= _bloqueo.EstaActivo;
        base.OnPreviewKeyDown(e);
    }

    private void AlCambiarElBloqueo(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(BloqueoDelPrograma.Mensaje))
        {
            return;
        }

        if (_bloqueo.EstaActivo)
        {
            _focoAntesDelBloqueo = FocusManager.GetFocusedElement(this);
        }

        Programa.IsEnabled = !_bloqueo.EstaActivo;
        Cortina.Visibility = _bloqueo.EstaActivo ? Visibility.Visible : Visibility.Collapsed;
        TextoDeLaCortina.Text = _bloqueo.Mensaje;
        if (_bloqueo.EstaActivo)
        {
            // El botón que tenía el foco quedó deshabilitado: sin esto, un lector de pantalla se quedaría callado.
            TextoDeLaCortina.Focus();
            UIElementAutomationPeer.CreatePeerForElement(TextoDeLaCortina).RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
        else
        {
            _focoAntesDelBloqueo?.Focus();
            _focoAntesDelBloqueo = null;
        }
    }

    private void MostrarPaginaActual() => Contenido.Navigate(_servicios.GetRequiredService(_viewModel.PaginaActual));

    private static string? Unir(params string?[] advertencias)
    {
        string unidas = string.Join("\n\n", advertencias.Where(a => a is not null));
        return unidas.Length > 0 ? unidas : null;
    }

    // El historial del Frame mantendría vivas todas las páginas visitadas.
    private void OlvidarPaginasAnteriores()
    {
        while (Contenido.CanGoBack)
        {
            Contenido.RemoveBackEntry();
        }
    }
}
