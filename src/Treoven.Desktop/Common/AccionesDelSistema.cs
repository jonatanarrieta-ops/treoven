using System.Diagnostics;
using System.IO;
using System.Windows;

namespace Treoven.Desktop.Common;

public interface IAccionesDelSistema
{
    void AbrirCarpeta(string carpeta);

    // Si Windows no tiene programa para ese archivo, lanza Win32Exception.
    void AbrirArchivo(string ruta);

    void MostrarEnLaCarpeta(string ruta);

    // Si otro programa tiene ocupado el portapapeles, lanza COMException.
    void CopiarArchivo(string ruta);

    void Reiniciar();
}

public sealed class AccionesDelSistema : IAccionesDelSistema
{
    public void AbrirCarpeta(string carpeta)
    {
        Directory.CreateDirectory(carpeta);
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{carpeta}\"") { UseShellExecute = true });
    }

    public void AbrirArchivo(string ruta) => Process.Start(new ProcessStartInfo(ruta) { UseShellExecute = true })?.Dispose();

    public void MostrarEnLaCarpeta(string ruta) =>
        Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{ruta}\"") { UseShellExecute = true })?.Dispose();

    public void CopiarArchivo(string ruta) => Clipboard.SetFileDropList([ruta]);

    public void Reiniciar()
    {
        ConfirmacionDeCierre.Omitir = true;
        try
        {
            Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, ArgumentList = { InstanciaUnica.ArgumentoReinicio } });
        }
        finally
        {
            // Aunque no se pueda abrir otra vez, este no debe seguir: ya no es la base que tiene en pantalla.
            System.Windows.Application.Current.Shutdown();
        }
    }
}
