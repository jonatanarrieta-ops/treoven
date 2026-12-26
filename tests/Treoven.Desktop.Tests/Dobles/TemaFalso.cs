using Treoven.Desktop.Tema;
using Treoven.Domain.Configuracion;

namespace Treoven.Desktop.Tests.Dobles;

internal sealed class TemaFalso : IAplicadorDeTema
{
    public Paleta? UltimaPaleta { get; private set; }

    public void Aplicar(Paleta paleta) => UltimaPaleta = paleta;
}
