using Treoven.Application.Inventario;
using Treoven.Domain.Inventario;

namespace Treoven.Desktop.Inventario;

public enum SentidoDeMovimiento
{
    Entra,
    Sale,
    Ajuste,
}

public static class Sentidos
{
    public static SentidoDeMovimiento De(MovimientoDeKardex movimiento)
    {
        ArgumentNullException.ThrowIfNull(movimiento);
        return movimiento.Tipo switch
        {
            TipoMovimiento.AjustePositivo or TipoMovimiento.AjusteNegativo or TipoMovimiento.AjusteDeCosto => SentidoDeMovimiento.Ajuste,
            _ => movimiento.Cantidad < 0 ? SentidoDeMovimiento.Sale : SentidoDeMovimiento.Entra,
        };
    }
}
