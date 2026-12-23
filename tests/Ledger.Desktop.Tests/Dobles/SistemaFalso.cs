using Ledger.Desktop.Common;

namespace Ledger.Desktop.Tests.Dobles;

internal sealed class SistemaFalso : IAccionesDelSistema
{
    public bool Reiniciado { get; private set; }

    public List<string> Abiertos { get; } = [];

    public Exception? ErrorAlAbrir { get; set; }

    public void AbrirCarpeta(string carpeta)
    {
    }

    public void AbrirArchivo(string ruta)
    {
        if (ErrorAlAbrir is not null)
        {
            throw ErrorAlAbrir;
        }

        Abiertos.Add(ruta);
    }

    public void Reiniciar() => Reiniciado = true;
}
