using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Balance;

// El botón "Guardados" y la lista que abre. Se enlaza a BalancesGuardadosViewModel.
public partial class ListaDeGuardados
{
    private const double Separacion = 4;

    private Window? _ventana;

    public ListaDeGuardados()
    {
        InitializeComponent();
        Lista.CustomPopupPlacementCallback = DebajoDelBoton;
    }

    public void Enfocar() => Boton.Focus();

    // Terminan en el mismo borde: el botón está a la derecha de la página y la lista es más ancha.
    private CustomPopupPlacement[] DebajoDelBoton(Size lista, Size boton, Point corrimiento)
    {
        double escala = boton.Width / Boton.ActualWidth;
        double izquierda = boton.Width - lista.Width + (Marco.Margin.Right * escala);
        return [new(new Point(izquierda, boton.Height + (Separacion * escala)), PopupPrimaryAxis.Horizontal)];
    }

    // Cuando avisa que se abrió, los renglones todavía no están.
    private void AlAbrir(object? sender, EventArgs e)
    {
        Boton.IsHitTestVisible = false;

        // Desde la ventana: Esc cierra la lista aunque el foco no esté en ella. Lo de la lista también pasa por ahí.
        _ventana = Window.GetWindow(this);
        _ventana?.PreviewKeyDown += AlPresionar;
        Dispatcher.InvokeAsync(EntrarALaLista, DispatcherPriority.Loaded);
    }

    private void EntrarALaLista()
    {
        if (Lista.IsOpen && !Renglones.MoveFocus(new TraversalRequest(FocusNavigationDirection.First)))
        {
            Marco.Focus();
        }
    }

    // Llega antes que la orden del botón. La lista avisa que se cerró cuando la pregunta de eliminar ya está abierta, y
    // Windows devolvería el foco a un renglón que ya no está.
    private void AlElegir(object sender, RoutedEventArgs e) => Enfocar();

    private void AlPresionar(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Enfocar();
            Lista.IsOpen = false;
            e.Handled = true;
        }
    }

    private void AlCerrar(object? sender, EventArgs e)
    {
        _ventana?.PreviewKeyDown -= AlPresionar;
        _ventana = null;

        // Un clic en el botón cierra la lista y después le llega a él: si lo recibiera, la volvería a abrir.
        Dispatcher.InvokeAsync(() => Boton.IsHitTestVisible = true, DispatcherPriority.Background);

        // Si se cerró por un clic en otro control, el foco es de ese.
        if (Marco.IsKeyboardFocusWithin || FocoPerdido.En(this))
        {
            Enfocar();
        }
    }
}
