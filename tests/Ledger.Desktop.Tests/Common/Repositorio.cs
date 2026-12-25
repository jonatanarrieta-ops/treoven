using System.IO;

namespace Ledger.Desktop.Tests.Common;

internal static class Repositorio
{
    public static string Raiz()
    {
        var carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (carpeta is not null && !File.Exists(Path.Combine(carpeta.FullName, "Ledger.slnx")))
        {
            carpeta = carpeta.Parent;
        }

        return carpeta.ShouldNotBeNull("No se encontró Ledger.slnx.").FullName;
    }
}
