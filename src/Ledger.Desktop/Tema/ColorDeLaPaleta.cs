using Ledger.Application.Configuracion;
using Ledger.Domain.Configuracion;

namespace Ledger.Desktop.Tema;

public sealed class ColorDeLaPaleta : IColorDeLaPaleta
{
    public ColorDeMarca De(Paleta paleta)
    {
        var principal = Paletas.De(paleta).Principal;
        return new ColorDeMarca(principal.R, principal.G, principal.B);
    }
}
