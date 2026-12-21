using System.Diagnostics;
using System.IO;

namespace Ledger.Desktop.Common;

public interface IAccionesDelSistema
{
    void AbrirCarpeta(string carpeta);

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

    public void Reiniciar()
    {
        ConfirmacionDeCierre.Omitir = true;
        Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, ArgumentList = { InstanciaUnica.ArgumentoReinicio } });
        System.Windows.Application.Current.Shutdown();
    }
}
