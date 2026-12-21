using Ledger.Domain.Common;
using Ledger.Domain.Compras;

namespace Ledger.Domain.Productos;

// Lo que se cuenta y se vende de un producto (RF-PRO-05): una talla, un color o, en la primera versión, el producto
// mismo. El stock, el precio real y el kardex son de la presentación. Solo cambia a través de su producto.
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

    // En pantalla se llama "Precio real": el promedio de lo que le cuesta esta presentación al negocio.
    public Money Costo { get; private set; }

    internal void CambiarCodigo(string? codigo) => Codigo = codigo;

    internal void CambiarCosto(Money costo) => Costo = costo;

    internal void SumarStock(int cantidad) => StockActual += cantidad;

    // Costo promedio ponderado (RF-COM-02): (stock × costo actual + entra × costo que entra) ÷ stock nuevo.
    internal void PromediarCosto(int cantidad, Money costoUnitario) =>
        Costo = StockActual == 0
            ? costoUnitario
            : Money.De(((StockActual * Costo.Valor) + (cantidad * costoUnitario.Valor)) / (StockActual + cantidad));

    // Si nada cambió el precio real después de la compra, vuelve exactamente al de antes. Si otra compra lo
    // cambió, se descuenta esta del promedio; y si eso no es posible (sin stock o daría negativo), se conserva.
    internal void DescontarCompraDelCosto(CompraLinea linea)
    {
        int restante = StockActual - linea.Cantidad;
        if (Costo == linea.CostoResultante)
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
