using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Compras;

public partial class VentanaNuevaCompra
{
    private readonly NuevaCompraViewModel _viewModel;
    private bool _llegaConTab;

    public VentanaNuevaCompra(NuevaCompraViewModel viewModel, IDialogos dialogos)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();

        TeclaDeBusqueda.Conectar(this, Buscador);
        viewModel.LineaPorEnfocar += (_, linea) => Enfocar(linea);
        viewModel.CampoPorEnfocar += (_, campo) => Enfocar(campo);
        viewModel.Registrada += (_, _) => Close();
        AddHandler(GotFocusEvent, new RoutedEventHandler(AlEnfocar));
        Loaded += (_, _) => Buscador.Focus();

        // A medio guardar no se cierra ni se pregunta: al terminar se cierra sola, o dice por qué no se guardó.
        Closing += (_, e) => e.Cancel = viewModel.Guardando;
        ConfirmacionDeCierre.Activar(
            this,
            () => viewModel.AdvertenciaAlCerrar is not null,
            () => dialogos.ConfirmarAsync("Descartar compra", viewModel.AdvertenciaAlCerrar!, "Descartar"));
    }

    // El número de la compra que se guardó; nulo si se cerró sin guardar.
    public async Task<int?> MostrarAsync()
    {
        await _viewModel.CargarAsync();
        Owner = System.Windows.Application.Current.MainWindow;
        ShowDialog();
        return _viewModel.NumeroRegistrado;
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        _llegaConTab = e.Key == Key.Tab;
    }

    protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseDown(e);
        _llegaConTab = false;
    }

    // Esc cierra primero la búsqueda, como cierra una lista desplegada. Las del proveedor y la fecha la atienden antes de
    // llegar aquí.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.Key != Key.Escape)
        {
            return;
        }

        e.Handled = true;
        if (_viewModel.Buscando)
        {
            _viewModel.Texto = string.Empty;
            Buscador.Focus();
        }
        else if (!e.IsRepeat)
        {
            Close();
        }
    }

    private void AlPresionarEnElBuscador(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            if (!e.IsRepeat)
            {
                _viewModel.AgregarPrimeroCommand.Execute(null);
            }

            e.Handled = true;
        }
        else if (e.Key == Key.Down && !_viewModel.SinResultados)
        {
            Resultados.TraerALaVista(0);
            Resultados.Enfocar(0);
            e.Handled = true;
        }
    }

    // El cursor queda en lo que hay que escribir: la cantidad o, si lo que está mal es el costo, el costo.
    private void Enfocar(LineaPorComprar linea)
    {
        Lineas.UpdateLayout();
        var fila = (ContentPresenter)Lineas.ItemContainerGenerator.ContainerFromItem(linea);
        bool faltaElCosto = linea is { Error: not null, Cantidad: > 0 };
        var campo = (TextBox)fila.ContentTemplate.FindName(faltaElCosto ? "Costo" : "Cantidad", fila);
        campo.Focus();
        campo.SelectAll();

        // De última: al recibir el foco, el campo se trae a la vista él solo y dejaría la línea cortada.
        fila.BringIntoView();
    }

    private void Enfocar(CampoDeCompra campo)
    {
        Control control = campo switch
        {
            CampoDeCompra.Buscador => Buscador,
            CampoDeCompra.Proveedor => Proveedor,
            CampoDeCompra.Fecha => Fecha,
            CampoDeCompra.Cargos => Cargos,
            _ => Guardar,
        };
        control.Focus();
        if (Keyboard.FocusedElement is TextBox texto)
        {
            texto.SelectAll();
        }
    }

    // Al llegar a un campo con Tab, lo que se escriba reemplaza lo que tenía. Al volver de otra ventana o de un menú no: ahí
    // se sigue escribiendo. Por eso GotFocus y no GotKeyboardFocus, que también se da al volver.
    private void AlEnfocar(object sender, RoutedEventArgs e)
    {
        if (_llegaConTab && e.OriginalSource is TextBox campo)
        {
            campo.SelectAll();
        }
    }

    private void AlNoEntenderLaFecha(object? sender, DatePickerDateValidationErrorEventArgs e) =>
        _viewModel.AvisarFechaNoEntendida();

    // Con la línea se va el botón que tiene el foco.
    private void AlQuitarUnaLinea(object sender, RoutedEventArgs e) => Buscador.Focus();

    private void AlCancelar(object sender, RoutedEventArgs e) => Close();
}
