namespace Ledger.Desktop.Inventario;

// Productos pide que la página de movimientos se abra con un producto. Se toma una sola vez.
public sealed class ProductoPorAbrir
{
    private (Guid ProductoId, bool Ajustar)? _pedido;

    // Ajustar: se llega a corregir el stock, no solo a mirar.
    public void Pedir(Guid productoId, bool ajustar = false) => _pedido = (productoId, ajustar);

    public (Guid ProductoId, bool Ajustar)? Tomar()
    {
        var pedido = _pedido;
        _pedido = null;
        return pedido;
    }
}
