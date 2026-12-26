using Ivranoq.Application.Configuracion;
using Ivranoq.Domain.Configuracion;

namespace Ivranoq.Desktop.Tema;

public sealed class ColorDeLaPaleta : IColorDeLaPaleta
{
    public ColorDeMarca De(Paleta paleta)
    {
        var principal = Paletas.De(paleta).Principal;
        return new ColorDeMarca(principal.R, principal.G, principal.B);
    }
}
