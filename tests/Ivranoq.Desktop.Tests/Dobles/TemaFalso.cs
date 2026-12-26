using Ivranoq.Desktop.Tema;
using Ivranoq.Domain.Configuracion;

namespace Ivranoq.Desktop.Tests.Dobles;

internal sealed class TemaFalso : IAplicadorDeTema
{
    public Paleta? UltimaPaleta { get; private set; }

    public void Aplicar(Paleta paleta) => UltimaPaleta = paleta;
}
