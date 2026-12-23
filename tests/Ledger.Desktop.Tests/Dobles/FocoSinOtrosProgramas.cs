using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Ledger.Desktop.Tests.Dobles;

// Cuando otro programa pasa al frente, Windows le quita el foco a la ventana y casi nunca dice a cuál se lo da. Aquí lo recupera
// sin volver al frente, y WPF no se entera de que se fue ni de que volvió: solo lo mueven las ventanas de la prueba.
internal static class FocoSinOtrosProgramas
{
    private const int RecibeElFoco = 0x0007;
    private const int PierdeElFoco = 0x0008;

    // Antes de abrir la ventana.
    public static void Conservar(Window ventana) => ventana.SourceInitialized += (_, _) =>
        ((HwndSource)PresentationSource.FromVisual(ventana)).AddHook(
            (nint propia, int mensaje, nint otra, nint _, ref bool atendido) =>
            {
                if (mensaje == PierdeElFoco && (otra == 0 || otra == propia || HwndSource.FromHwnd(otra) is null))
                {
                    atendido = true;
                    ventana.Dispatcher.InvokeAsync(() => Recuperar(propia), DispatcherPriority.Send);
                }
                else if (mensaje == RecibeElFoco)
                {
                    // Si WPF lo tiene en otra ventana, este sí es un cambio de verdad.
                    atendido |= Keyboard.FocusedElement is DependencyObject conElFoco && Window.GetWindow(conElFoco) == ventana;
                }

                return 0;
            });

    private static void Recuperar(nint ventana)
    {
        if (GetFocus() == 0)
        {
            SetFocus(ventana);
        }
    }

    // Solo ven y cambian el foco de este hilo.
    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint GetFocus();

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint SetFocus(nint ventana);
}
