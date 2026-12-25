using System.ComponentModel;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Ventas.Vender;

public partial class VenderPage
{
    private const double AltoMinimoDeLasLineas = 124;

    private readonly VenderViewModel _viewModel;
    private Window? _ventana;
    private bool _codigoEnEspera;

    public VenderPage(VenderViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        TeclaDeBusqueda.Conectar(this, Buscador);
        Loaded += async (_, _) =>
        {
            Conectar();
            Buscador.Focus();
            await viewModel.CargarAsync();
        };
        Unloaded += (_, _) =>
        {
            Desconectar();
            viewModel.OlvidarLoCobrado();
        };
    }

    // El ViewModel y la ventana viven más que la página, así que hay que soltar lo que se les suscribe. Loaded puede
    // repetirse sin un Unloaded antes (al cambiar el tema de Windows). Las teclas se escuchan en la ventana porque el
    // foco sale de la página cuando desaparece el control que lo tenía.
    private void Conectar()
    {
        Desconectar();
        _viewModel.VentaRegistrada += AlRegistrarVenta;
        _viewModel.Carrito.PropertyChanged += AlTerminarDeCobrar;
        _ventana = Window.GetWindow(this);
        if (_ventana is not null)
        {
            _ventana.PreviewKeyDown += AlPresionarTecla;
            _ventana.PreviewTextInput += AlEscribir;
        }
    }

    private void Desconectar()
    {
        _viewModel.VentaRegistrada -= AlRegistrarVenta;
        _viewModel.Carrito.PropertyChanged -= AlTerminarDeCobrar;
        if (_ventana is not null)
        {
            _ventana.PreviewKeyDown -= AlPresionarTecla;
            _ventana.PreviewTextInput -= AlEscribir;
            _ventana = null;
        }
    }

    // Si la vitrina se acomoda después de darle el foco al buscador, Windows avisa ficha por ficha a los programas de
    // accesibilidad, y con fotos la ventana se queda quieta varios segundos.
    private void AlRegistrarVenta(object? sender, EventArgs e)
    {
        ZonaDeCobro.ScrollToTop();
        UpdateLayout();
        Buscador.Focus();
    }

    // Seleccionado se sigue viendo y Enter lo agrega, pero otro código lo reemplaza en vez de pegársele.
    private void AlTerminarDeCobrar(object? sender, PropertyChangedEventArgs e)
    {
        if (_codigoEnEspera && !_viewModel.Carrito.Cobrando)
        {
            _codigoEnEspera = false;
            Buscador.SelectAll();
        }
    }

    private async void AlPresionarTecla(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F12)
        {
            e.Handled = true;

            // Dejarla presionada intentaría cobrar otra vez, ya sin productos, y el error haría creer que la venta falló.
            if (!e.IsRepeat)
            {
                await CobrarAsync();
            }
        }
    }

    private async Task CobrarAsync()
    {
        var fecha = Cobro.EscribiendoLaFecha ? Keyboard.FocusedElement : null;
        if (fecha is not null)
        {
            BotonCobrar.Focus();
        }

        try
        {
            await _viewModel.CobrarCommand.ExecuteAsync(null);
        }
        finally
        {
            if (fecha is not null && BotonCobrar.IsFocused)
            {
                fecha.Focus();
            }
        }
    }

    // Escribir con el foco en un botón busca. Un lector de barras termina en Enter, que sobre la última ficha tocada
    // sumaría otra unidad de ese producto en vez del que se leyó.
    private void AlEscribir(object sender, TextCompositionEventArgs e)
    {
        // Otro código se pegaría al que quedó esperando a que se guarde la venta, y se perderían los dos.
        if (_codigoEnEspera && _viewModel.Carrito.Cobrando && (Buscador.IsFocused || Keyboard.FocusedElement is ButtonBase or Window))
        {
            e.Handled = true;
            return;
        }

        if (Keyboard.FocusedElement is ButtonBase or Window && !string.IsNullOrWhiteSpace(e.Text) && !char.IsControl(e.Text[0]))
        {
            // Lo seleccionado se reemplaza, como en cualquier campo. Se mira antes porque al recibir el foco se suelta.
            int seleccionado = Buscador.SelectionLength;
            int inicio = seleccionado > 0 ? Buscador.SelectionStart : Buscador.Text.Length;
            Buscador.Focus();
            Buscador.Select(inicio, seleccionado);
            Buscador.SelectedText = e.Text;
            Buscador.CaretIndex = Buscador.SelectionStart + Buscador.SelectionLength;
            e.Handled = true;
        }
    }

    private void AlPresionarEnElBuscador(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            if (!e.IsRepeat)
            {
                _codigoEnEspera = _viewModel.Carrito.Cobrando && !string.IsNullOrWhiteSpace(Buscador.Text);
                _viewModel.AgregarBuscadoCommand.Execute(null);
                if (!_codigoEnEspera)
                {
                    Buscador.SelectAll();
                }
            }

            e.Handled = true;
        }
    }

    private void AlElegirCategoria(object sender, RoutedEventArgs e) => MostrarLaCategoriaElegida();

    private void AlCambiarElAnchoDeLasCategorias(object sender, SizeChangedEventArgs e) => MostrarLaCategoriaElegida();

    private void MostrarLaCategoriaElegida()
    {
        var elegida = _viewModel.Categorias.FirstOrDefault(c => c.EsElegida);
        (Filtros.ItemContainerGenerator.ContainerFromItem(elegida) as FrameworkElement)?.BringIntoView();
    }

    private void AlMostrarLinea(object sender, RoutedEventArgs e) => ((FrameworkElement)sender).BringIntoView();

    // Al quitar una línea o todas se va el botón que tiene el foco.
    private void AlQuitarLasLineas(object sender, RoutedEventArgs e)
    {
        if (!_viewModel.Carrito.Cobrando)
        {
            Buscador.Focus();
        }
    }

    private void AlCambiarElAlto(object sender, SizeChangedEventArgs e) =>
        ZonaDeCobro.MaxHeight = Math.Max(0, e.NewSize.Height - AltoMinimoDeLasLineas);
}
