using Ledger.Desktop.Common;

namespace Ledger.Desktop.Tests.Dobles;

internal sealed class SistemaFalso : IAccionesDelSistema
{
    public bool Reiniciado { get; private set; }

    public void AbrirCarpeta(string carpeta)
    {
    }

    public void Reiniciar() => Reiniciado = true;
}
