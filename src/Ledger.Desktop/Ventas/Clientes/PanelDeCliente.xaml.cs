using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Ledger.Desktop.Ventas.Clientes;

public partial class PanelDeCliente
{
    // En la lista, antes de las compras va el formulario.
    private const int PosicionDeLaPrimeraCompra = 1;

    // A la que se entra con Tab: la última que tuvo el foco.
    private int _compraActual;

    public PanelDeCliente() => InitializeComponent();

    // Recién abierto el panel, el formulario no está dibujado y no recibiría el foco.
    public void EscribirElNombre()
    {
        UpdateLayout();
        Nombre.Focus();
    }

    public void VolverArriba()
    {
        _compraActual = 0;
        (Contenido.Template.FindName("Desplazamiento", Contenido) as ScrollViewer)?.ScrollToTop();
    }

    // WPF solo sabe moverse entre las compras ya dibujadas y se saltaría las demás. Ninguna es parada del tabulador: así,
    // desde cualquiera, Tab sale a los botones y Mayús+Tab vuelve al formulario. Aquí se entra a ellas y se recorren.
    private void AlPresionarTecla(object sender, KeyEventArgs e)
    {
        bool atras = e.KeyboardDevice.Modifiers == ModifierKeys.Shift;
        e.Handled = e.Key switch
        {
            Key.Tab when !atras && Contacto.IsKeyboardFocusWithin => EnfocarCompra(_compraActual),
            Key.Tab when atras && BotonGuardar.IsKeyboardFocused => EnfocarCompra(_compraActual),
            Key.Down when EstaEnUnaCompra() => EnfocarCompra(_compraActual + 1),
            Key.Up when EstaEnUnaCompra() => EnfocarCompra(_compraActual - 1),
            _ => false,
        };
    }

    private void AlEnfocarCompra(object sender, KeyboardFocusChangedEventArgs e) =>
        _compraActual = Compras().IndexOf((CompraDelCliente)((FrameworkElement)sender).DataContext);

    private static bool EstaEnUnaCompra() => Keyboard.FocusedElement is Button { DataContext: CompraDelCliente };

    private ObservableCollection<CompraDelCliente> Compras() => ((EditorDeClienteViewModel)DataContext).Historial;

    // Primero se dibuja y luego se enfoca. Pasados los extremos se queda en la primera o en la última.
    private bool EnfocarCompra(int compra)
    {
        int cuantas = Compras().Count;
        if (cuantas == 0)
        {
            return false;
        }

        int posicion = Math.Clamp(compra, 0, cuantas - 1) + PosicionDeLaPrimeraCompra;
        (VisualTreeHelper.GetParent(Formulario) as VirtualizingPanel)?.BringIndexIntoViewPublic(posicion);
        Contenido.UpdateLayout();
        return Contenido.ItemContainerGenerator.ContainerFromIndex(posicion) is ContentPresenter fila
            && VisualTreeHelper.GetChildrenCount(fila) > 0
            && VisualTreeHelper.GetChild(fila, 0) is Button boton
            && boton.Focus();
    }
}
