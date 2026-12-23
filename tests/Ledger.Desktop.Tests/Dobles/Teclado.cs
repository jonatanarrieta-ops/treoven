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

    // La presiona y la suelta. WPF recuerda la última que quedó presionada, y la prueba siguiente la recibiría repetida.
    public static void Presionar(Key tecla, bool mayus = false)
    {
        var origen = DondeEstaElFoco().ShouldNotBeNull("Ninguna ventana de la prueba tiene el foco.");
        var estado = new byte[256];
        estado[Mayus] = mayus ? Presionada : (byte)0;
        SetKeyboardState(estado).ShouldBeTrue();
        try
        {
            Mandar(tecla, Keyboard.PreviewKeyDownEvent, origen);
        }
        finally
        {
            SetKeyboardState(new byte[256]);

            // La tecla pudo cerrar la ventana y dejar el foco en ninguna parte.
            Mandar(tecla, Keyboard.PreviewKeyUpEvent, DondeEstaElFoco() ?? origen);
        }
    }

    // Queda presionada hasta Soltar: para WPF, sostenerla otra vez es una repetición.
    public static void Sostener(Key tecla) =>
        Mandar(tecla, Keyboard.PreviewKeyDownEvent, DondeEstaElFoco());

    public static void Soltar(Key tecla) => Mandar(tecla, Keyboard.PreviewKeyUpEvent, DondeEstaElFoco());

    private static PresentationSource? DondeEstaElFoco() =>
        Keyboard.FocusedElement is DependencyObject conElFoco ? PresentationSource.FromDependencyObject(conElFoco) : null;

    private static void Mandar(Key tecla, RoutedEvent evento, PresentationSource? origen)
    {
        InputManager.Current.ProcessInput(
            new KeyEventArgs(Keyboard.PrimaryDevice, origen, Environment.TickCount, tecla) { RoutedEvent = evento });
    }

    // Solo cambia lo que ve este hilo.
    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetKeyboardState(byte[] estado);
}
