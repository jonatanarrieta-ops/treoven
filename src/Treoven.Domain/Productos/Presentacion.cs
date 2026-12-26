using Treoven.Domain.Common;
using Treoven.Domain.Compras;

namespace Treoven.Domain.Productos;

public sealed class Presentacion : Entidad
{
    internal Presentacion(Guid productoId) => ProductoId = productoId;

    private Presentacion()
    {
    }

    public Guid ProductoId { get; private set; }

    public string? Codigo { get; private set; }

    public string? Talla { get; private set; }

    public string? Color { get; private set; }

    public int StockActual { get; private set; }

    public Money Costo { get; private set; }

    internal void CambiarCodigo(string? codigo) => Codigo = codigo;

    internal void CambiarCosto(Money costo) => Costo = costo;

    internal void SumarStock(int cantidad) => StockActual += cantidad;

    internal void PromediarCosto(int cantidad, Money costoUnitario) =>
        Costo = StockActual == 0
            ? costoUnitario
            : Money.De(((StockActual * Costo.Valor) + (cantidad * costoUnitario.Valor)) / (StockActual + cantidad));

    // Volver al precio anterior evita el error de redondeo. No vale si después entró otra compra o se anuló una de las
    // de antes: el costo puede coincidir por casualidad, y el anterior no cuenta la nueva o todavía cuenta la anulada.
    internal void DescontarCompraDelCosto(CompraLinea linea, bool hayCambioPosterior)
    {
        int restante = StockActual - linea.Cantidad;
        if (!hayCambioPosterior && Costo == linea.CostoResultante)
        {
            Costo = linea.CostoAnterior;
        }
        else if (restante > 0)
        {
            decimal costo = ((StockActual * Costo.Valor) - (linea.Cantidad * linea.CostoUnitarioFinal.Valor)) / restante;
            if (costo >= 0)
            {
                Costo = Money.De(costo);
            }
        }
    }
}
