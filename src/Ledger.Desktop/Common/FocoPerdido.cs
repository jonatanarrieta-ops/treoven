using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace Ledger.Desktop.Common;

// Cuando desaparece el control que tenía el foco, el teclado se queda en la ventana y la página debe llevarlo a otro sitio.
public static class FocoPerdido
{
    // Con un cuadro o una ventana encima no se perdió: lo tiene la de encima, y la página está deshabilitada.
    public static bool En(FrameworkElement pagina)
    {
        ArgumentNullException.ThrowIfNull(pagina);
        return pagina.IsLoaded && !ComponentDispatcher.IsThreadModal && Keyboard.FocusedElement is null or Window;
    }
}
