using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace Treoven.Desktop.Common;

// Cuando desaparece el control que tenía el foco, el teclado se queda en la ventana.
public static class FocoPerdido
{
    // Con un cuadro o una ventana encima no se perdió. El foco lo tiene la de encima, y la página está deshabilitada.
    public static bool En(FrameworkElement pagina)
    {
        ArgumentNullException.ThrowIfNull(pagina);
        return pagina.IsLoaded && !ComponentDispatcher.IsThreadModal && Keyboard.FocusedElement is null or Window;
    }
}
