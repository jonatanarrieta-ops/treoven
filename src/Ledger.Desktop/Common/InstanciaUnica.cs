using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Ledger.Desktop.Common;

// Un solo Ledger abierto por carpeta de datos: con dos, restaurar un respaldo en uno reemplazaría la base mientras el
// otro la usa. El nombre lleva la carpeta, así que una de pruebas (LEDGER_CARPETA_DATOS) no choca con la real.
// "Local\" limita el nombre a la sesión de Windows del usuario.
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

    // Devuelve null si ya hay otro Ledger abierto con la misma carpeta de datos.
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
            // El anterior se cerró sin soltarlo (por ejemplo, lo terminó el Administrador de tareas): ya no está.
            reservado = true;
        }

        if (reservado)
        {
            return new InstanciaUnica(mutex);
        }

        mutex.Dispose();
        return null;
    }

    // Devuelve false si no encontró la ventana (por ejemplo, el otro todavía está abriendo).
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
                    // Solo si está minimizada: si estaba maximizada, restaurarla la achicaría.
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
