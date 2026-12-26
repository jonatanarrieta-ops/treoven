using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using Treoven.Desktop.Common;

namespace Treoven.Desktop.Balance;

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

    // La lista es más ancha que el botón y termina en su mismo borde derecho.
    private CustomPopupPlacement[] DebajoDelBoton(Size lista, Size boton, Point corrimiento)
    {
        double escala = boton.Width / Boton.ActualWidth;
        double izquierda = boton.Width - lista.Width + (Marco.Margin.Right * escala);
        return [new(new Point(izquierda, boton.Height + (Separacion * escala)), PopupPrimaryAxis.Horizontal)];
    }

    // Cuando la lista avisa que se abrió, los renglones todavía no están.
    private void AlAbrir(object? sender, EventArgs e)
    {
        Boton.IsHitTestVisible = false;

        // Se escucha en la ventana para que Esc cierre la lista aunque el foco no esté en ella.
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

    // Se enfoca antes de que corra la orden, porque después el renglón ya no existe y el foco se perdería.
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

        // Un clic en el botón cierra la lista y después le llega a él. Si lo recibiera, la volvería a abrir.
        Dispatcher.InvokeAsync(() => Boton.IsHitTestVisible = true, DispatcherPriority.Background);

        // Si se cerró por un clic en otro control, ese control se queda con el foco.
        if (Marco.IsKeyboardFocusWithin || FocoPerdido.En(this))
        {
            Enfocar();
        }
    }
}
