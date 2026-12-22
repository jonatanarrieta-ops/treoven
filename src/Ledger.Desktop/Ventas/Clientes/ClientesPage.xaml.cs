using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Ventas.Clientes;

public partial class ClientesPage
{
    private readonly ClientesViewModel _viewModel;
    private Guid? _elegido;
    private bool _porAcomodar;
    private bool _cambioElFiltro;

    public ClientesPage(ClientesViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        TeclaDeBusqueda.Conectar(this, Buscador);
        viewModel.PropertyChanged += AlCambiar;
        viewModel.Editor.PropertyChanged += AlCambiar;
        SizeChanged += AlCambiarElTamano;
        Loaded += async (_, _) => await viewModel.CargarAsync();
    }

    private void AlCambiar(object? sender, PropertyChangedEventArgs e)
    {
        _cambioElFiltro |= e.PropertyName is nameof(ClientesViewModel.Texto) or nameof(ClientesViewModel.SoloQueDeben);
        if (e.PropertyName is nameof(ClientesViewModel.Clientes) or nameof(EditorDeClienteViewModel.EstaAbierto))
        {
            PedirAcomodar();
        }
    }

    // El tamaño de la página y no el de la lista, que también cambia al salir un aviso: eso no debe deslizarla.
    private void AlCambiarElTamano(object sender, SizeChangedEventArgs e)
    {
        if (_viewModel.Editor.HayCliente)
        {
            PedirAcomodar();
        }
    }

    private void PedirAcomodar()
    {
        if (!_porAcomodar)
        {
            _porAcomodar = true;
            Dispatcher.InvokeAsync(Acomodar, DispatcherPriority.Loaded);
        }
    }

    // Al abrir el panel o cambiar el tamaño de la ventana las tarjetas pasan a otra fila o quedan fuera: la elegida, o la
    // que se acaba de cerrar, tiene que seguir a la vista.
    private void Acomodar()
    {
        _porAcomodar = false;
        if (_cambioElFiltro && _viewModel.Clientes.Count > 0)
        {
            // Los que más deben van primero.
            Tarjetas.TraerALaVista(0);
        }

        _cambioElFiltro = false;
        var elegido = _viewModel.Editor.Cliente?.Cliente.Id;
        int indice = IndiceDe(elegido ?? _elegido);
        if (elegido != _elegido)
        {
            Panel.VolverArriba();
        }

        _elegido = elegido;
        if (indice >= 0)
        {
            Tarjetas.TraerALaVista(indice);
        }

        // WPF tarda un poco más en soltar el foco de lo que desapareció.
        Dispatcher.InvokeAsync(() => RecuperarElFoco(indice), DispatcherPriority.Background);
    }

    private void RecuperarElFoco(int indice)
    {
        if (!IsLoaded || Keyboard.FocusedElement is not (null or Window))
        {
            return;
        }

        if (indice >= 0)
        {
            Tarjetas.Enfocar(indice);
        }
        else
        {
            Buscador.Focus();
        }
    }

    private int IndiceDe(Guid? cliente)
    {
        var tarjetas = _viewModel.Clientes;
        for (int i = 0; i < tarjetas.Count; i++)
        {
            if (tarjetas[i].Cliente.Id == cliente)
            {
                return i;
            }
        }

        return -1;
    }

    // El clic llega antes que la orden: se espera a que el panel esté abierto.
    private void AlCrearUnCliente(object sender, RoutedEventArgs e) =>
        Dispatcher.InvokeAsync(Panel.EscribirElNombre, DispatcherPriority.Loaded);
}
