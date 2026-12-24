using System.Diagnostics;
using System.IO;
using System.Windows;

namespace Ledger.Desktop.Common;

public interface IAccionesDelSistema
{
    void AbrirCarpeta(string carpeta);

    // Con el programa que Windows tenga para ese tipo de archivo. Si no tiene ninguno, lanza Win32Exception.
    void AbrirArchivo(string ruta);

    // El Explorador, con el archivo elegido.
    void MostrarEnLaCarpeta(string ruta);

    // Para pegarlo en un chat. Si otro programa tiene ocupado el portapapeles, lanza COMException.
    void CopiarArchivo(string ruta);

    // Cierra el programa y lo vuelve a abrir, para empezar con los datos restaurados.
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
        Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, ArgumentList = { InstanciaUnica.ArgumentoReinicio } });
        System.Windows.Application.Current.Shutdown();
    }
}
