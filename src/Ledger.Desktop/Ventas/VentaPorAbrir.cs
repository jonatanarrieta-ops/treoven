namespace Ledger.Desktop.Ventas;

public sealed record VentaElegida(Guid Id, int Numero);

// Otra pantalla (Inicio, Clientes) pide que "Ver ventas" se abra con una venta elegida. Se toma una sola vez.
public sealed class VentaPorAbrir
{
    private VentaElegida? _venta;

    public void Pedir(Guid ventaId, int numero) => _venta = new VentaElegida(ventaId, numero);

    public VentaElegida? Tomar()
    {
        var venta = _venta;
        _venta = null;
        return venta;
    }
}
