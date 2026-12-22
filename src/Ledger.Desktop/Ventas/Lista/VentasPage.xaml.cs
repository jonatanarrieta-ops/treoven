using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Ledger.Desktop.Ventas.Lista;

public partial class VentasPage
{
    private Window? _ventana;

    public VentasPage(VentasViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            Conectar();
            await viewModel.CargarAsync();
        };
        Unloaded += (_, _) => Desconectar();
    }

    // F2 se escucha en la ventana, que vive más que la página: hay que soltarla. Loaded puede repetirse sin un Unloaded.
    private void Conectar()
    {
        Desconectar();
        _ventana = Window.GetWindow(this);
        if (_ventana is not null)
        {
            _ventana.PreviewKeyDown += AlPresionarTecla;
        }
    }

    private void Desconectar()
    {
        if (_ventana is not null)
        {
            _ventana.PreviewKeyDown -= AlPresionarTecla;
            _ventana = null;
        }
    }

    private void AlPresionarTecla(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F2)
        {
            Buscador.Focus();
            Buscador.SelectAll();
            e.Handled = true;
        }
    }

    // Al recargar, la lista vuelve arriba: la venta elegida tiene que seguir a la vista.
    private void AlCambiarLaEleccion(object sender, SelectionChangedEventArgs e)
    {
        if (Lista.SelectedItem is { } elegida)
        {
            Lista.ScrollIntoView(elegida);
        }
    }
}
