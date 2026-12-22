using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace Ledger.Desktop.Tests.Dobles;

// Clics que recorren todo el camino de WPF, también el que cierra una lista abierta cuando se hace clic por fuera.
internal static class Raton
{
    private const uint Mover = 0x200;
    private const uint Bajar = 0x201;
    private const uint Subir = 0x202;
    private const int BotonIzquierdo = 1;
    private const byte Presionado = 0x80;

    public static void Clic(FrameworkElement elemento)
    {
        var centro = elemento.PointToScreen(new Point(elemento.ActualWidth / 2, elemento.ActualHeight / 2));
        var ventana = ((HwndSource)PresentationSource.FromVisual(elemento)).Handle;
        Mandar(ventana, Mover, centro);
        var estado = new byte[256];
        estado[BotonIzquierdo] = Presionado;
        SetKeyboardState(estado).ShouldBeTrue();
        try
        {
            Mandar(ventana, Bajar, centro);
        }
        finally
        {
            SetKeyboardState(new byte[256]);
        }

        Mandar(ventana, Subir, centro);
        if (Mouse.Captured is null)
        {
            ReleaseCapture();
        }

        AplicacionDePrueba.Esperar();
    }

    // Como hace Windows, el mensaje le llega a la ventana que tiene capturado el ratón. Si ninguna lo tiene, se le da a la
    // del elemento: el ratón de verdad está en otra parte y WPF descartaría el mensaje.
    private static void Mandar(nint ventana, uint mensaje, Point enPantalla)
    {
        if (GetCapture() == 0)
        {
            SetCapture(ventana);
        }

        nint destino = GetCapture();
        var punto = new Punto { X = (int)enPantalla.X, Y = (int)enPantalla.Y };
        ScreenToClient(destino, ref punto).ShouldBeTrue();
        SendMessage(destino, mensaje, mensaje == Bajar ? BotonIzquierdo : 0, (punto.Y << 16) | (punto.X & 0xFFFF));
    }

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint GetCapture();

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint SetCapture(nint ventana);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ScreenToClient(nint ventana, ref Punto punto);

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint SendMessage(nint ventana, uint mensaje, nint botones, nint posicion);

    // Solo cambia lo que ve este hilo.
    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetKeyboardState(byte[] estado);

    [StructLayout(LayoutKind.Sequential)]
    private struct Punto
    {
        public int X;
        public int Y;
    }
}
