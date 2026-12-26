using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;

namespace Treoven.Desktop.Common;

// Con dos Treoven en la misma carpeta, restaurar un respaldo en uno reemplazaría la base mientras el otro la usa.
public sealed partial class InstanciaUnica : IDisposable
{
    // Al reiniciar después de restaurar, el programa anterior todavía se está cerrando y conserva el nombre un momento.
    public const string ArgumentoReinicio = "--reinicio";

    // Es el AppMutex de Treoven.iss. Con Global se ve también desde la sesión de otra cuenta de Windows.
    public const string NombreParaElInstalador = @"Global\Treoven-abierto";

    private static readonly TimeSpan EsperaAlReiniciar = TimeSpan.FromSeconds(15);

    private const int RestaurarVentana = 9;

    private readonly Mutex _mutex;
    private readonly Mutex? _avisoAlInstalador;

    private InstanciaUnica(Mutex mutex)
    {
        _mutex = mutex;
        _avisoAlInstalador = AvisarAlInstalador();
    }

    public static string Nombre(string carpetaDeDatos)
    {
        string carpeta = Path.TrimEndingDirectorySeparator(Path.GetFullPath(carpetaDeDatos)).ToUpperInvariant();
        return @"Local\Treoven-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(carpeta)));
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
        _avisoAlInstalador?.Dispose();
    }

    // Que exista ya es el aviso: nadie lo toma, así que no impide abrir otro Treoven con otra carpeta de datos.
    private static Mutex? AvisarAlInstalador()
    {
        try
        {
            if (MutexAcl.TryOpenExisting(NombreParaElInstalador, MutexRights.Synchronize, out var abierto))
            {
                return abierto;
            }

            using var cuenta = WindowsIdentity.GetCurrent();
            var permisos = new MutexSecurity();
            permisos.AddAccessRule(new MutexAccessRule(cuenta.User!, MutexRights.FullControl, AccessControlType.Allow));
            permisos.AddAccessRule(new MutexAccessRule(
                new SecurityIdentifier(WellKnownSidType.WorldSid, null), MutexRights.Synchronize, AccessControlType.Allow));
            return MutexAcl.Create(initiallyOwned: false, NombreParaElInstalador, out _, permisos);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or WaitHandleCannotBeOpenedException)
        {
            // Sin el aviso, el instalador no pide cerrar el programa, pero se puede seguir vendiendo.
            return null;
        }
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
