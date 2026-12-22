using System.ComponentModel;
using System.Windows;
using System.Windows.Threading;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Caja;

public partial class CajaPage
{
    // Por debajo de este ancho, los paneles van más juntos y la lista no dice lo que va quedando.
    private const double AnchoCompleto = 940;

    public static readonly DependencyProperty EstrechaProperty = DependencyProperty.Register(
        nameof(Estrecha), typeof(bool), typeof(CajaPage), new PropertyMetadata(false));

    private readonly CajaViewModel _viewModel;
    private Window? _ventana;

    public CajaPage(CajaViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        CursorEnCampo.SeleccionarAlLlegarConTab(this);
        SizeChanged += (_, e) => Estrecha = e.NewSize.Width < AnchoCompleto;
        viewModel.BasePorCorregir += (_, _) => CursorEnCampo.Llevar(Base);
        viewModel.PropertyChanged += AlCambiarDeVista;
        IsKeyboardFocusWithinChanged += AlVolver;
        Unloaded += (_, _) => SoltarLaVentana();
        Loaded += async (_, _) =>
        {
            SoltarLaVentana();
            _ventana = Window.GetWindow(this);
            _ventana?.Activated += AlVolver;
            await viewModel.CargarAsync();
        };
    }

    public bool Estrecha
    {
        get => (bool)GetValue(EstrechaProperty);
        set => SetValue(EstrechaProperty, value);
    }

    // La ventana vive más que la página: suscrita a ella, no se liberaría.
    private void SoltarLaVentana()
    {
        _ventana?.Activated -= AlVolver;
        _ventana = null;
    }

    private async void AlVolver(object? sender, EventArgs e) => await _viewModel.RevisarElDiaAsync();

    private async void AlVolver(object sender, DependencyPropertyChangedEventArgs e) => await _viewModel.RevisarElDiaAsync();

    // Con la vista se va el botón que tenía el foco. Se espera a que la nueva esté dibujada y a que WPF
    // note que ese botón ya no se ve, que lo hace con prioridad Input.
    private void AlCambiarDeVista(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CajaViewModel.Vista))
        {
            Dispatcher.InvokeAsync(RecuperarElFoco, DispatcherPriority.Background);
        }
    }

    private void RecuperarElFoco()
    {
        if (!FocoPerdido.En(this))
        {
            return;
        }

        switch (_viewModel.Vista)
        {
            case VistaDeCaja.Abierta:
                Abierta.Enfocar();
                break;
            case VistaDeCaja.SinAbrir:
                CursorEnCampo.Llevar(Base);
                break;
            case VistaDeCaja.SinCerrar:
                CerrarLaPendiente.Focus();
                break;
            case VistaDeCaja.Cerrada:
                Reabrir.Focus();
                break;
        }
    }
}
