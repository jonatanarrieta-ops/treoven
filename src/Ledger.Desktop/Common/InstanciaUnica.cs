using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Ledger.Desktop.Common;

// Con dos Ledger en la misma carpeta, restaurar un respaldo en uno reemplazaría la base mientras el otro la usa.
public sealed partial class InstanciaUnica : IDisposable
{
    // Al reiniciar después de restaurar, el programa anterior todavía se está cerrando y conserva el nombre un momento.
    public const string ArgumentoReinicio = "--reinicio";

    private static readonly TimeSpan EsperaAlReiniciar = TimeSpan.FromSeconds(15);

    private const int RestaurarVentana = 9;

    private readonly Mutex _mutex;

    private InstanciaUnica(Mutex mutex)
    {
        _mutex = mutex;
    }

    public static string Nombre(string carpetaDeDatos)
    {
        string carpeta = Path.TrimEndingDirectorySeparator(Path.GetFullPath(carpetaDeDatos)).ToUpperInvariant();
        return @"Local\Ledger-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(carpeta)));
    }

    public static InstanciaUnica? Reservar(string carpetaDeDatos, IEnumerable<string> argumentos)
    {
        ArgumentNullException.ThrowIfNull(argumentos);
        var espera = argumentos.Contains(ArgumentoReinicio) ? EsperaAlReiniciar : TimeSpan.Zero;
        var mutex = new Mutex(initiallyOwned: false, Nombre(carpetaDeDatos));
        bool reservado;
        try
        {
            reservado = mutex.WaitOne(espera);
        }
        catch (AbandonedMutexException)
        {
            // El programa anterior se cerró sin soltar el nombre, así que ya no está.
            reservado = true;
        }

        if (reservado)
        {
            return new InstanciaUnica(mutex);
        }

        mutex.Dispose();
        return null;
    }

    public static bool MostrarLaQueYaEstaAbierta()
    {
        using var actual = Process.GetCurrentProcess();
        bool mostrada = false;
        foreach (var otro in Process.GetProcessesByName(actual.ProcessName))
        {
            using (otro)
            {
                nint ventana = otro.Id == actual.Id ? 0 : otro.MainWindowHandle;
                if (ventana != 0)
                {
                    // Si estaba maximizada, restaurarla la achicaría.
                    if (IsIconic(ventana))
                    {
                        ShowWindow(ventana, RestaurarVentana);
                    }

                    mostrada |= SetForegroundWindow(ventana);
                }
            }
        }

        return mostrada;
    }

    public void Dispose()
    {
        _mutex.ReleaseMutex();
        _mutex.Dispose();
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetForegroundWindow(nint ventana);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ShowWindow(nint ventana, int modo);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsIconic(nint ventana);
}
