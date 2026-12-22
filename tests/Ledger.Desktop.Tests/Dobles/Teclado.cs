using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;

namespace Ledger.Desktop.Tests.Dobles;

// Teclas que recorren todo el camino de WPF, también el que mueve el foco con Tab. Lanzar solo el evento no lo mueve.
internal static class Teclado
{
    // La izquierda: WPF pregunta por cada una de las dos.
    private const int Mayus = 0xA0;
    private const byte Presionada = 0x80;

    public static void Presionar(Key tecla, bool mayus = false)
    {
        var estado = new byte[256];
        estado[Mayus] = mayus ? Presionada : (byte)0;
        SetKeyboardState(estado).ShouldBeTrue();
        try
        {
            var origen = PresentationSource.FromDependencyObject((DependencyObject)Keyboard.FocusedElement);
            InputManager.Current.ProcessInput(new KeyEventArgs(Keyboard.PrimaryDevice, origen, Environment.TickCount, tecla)
            {
                RoutedEvent = Keyboard.PreviewKeyDownEvent,
            });
        }
        finally
        {
            SetKeyboardState(new byte[256]);
        }
    }

    // Solo cambia lo que ve este hilo.
    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetKeyboardState(byte[] estado);
}
