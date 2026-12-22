using Ledger.Desktop.Tema;
using Ledger.Domain.Configuracion;

namespace Ledger.Desktop.Tests.Dobles;

internal sealed class TemaFalso : IAplicadorDeTema
{
    public Paleta? UltimaPaleta { get; private set; }

    public void Aplicar(Paleta paleta) => UltimaPaleta = paleta;
}
