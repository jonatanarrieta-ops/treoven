namespace Ivranoq.Desktop.Inventario;

public sealed class ProductoPorAbrir
{
    private (Guid ProductoId, bool Ajustar)? _pedido;

    public void Pedir(Guid productoId, bool ajustar = false) => _pedido = (productoId, ajustar);

    public (Guid ProductoId, bool Ajustar)? Tomar()
    {
        var pedido = _pedido;
        _pedido = null;
        return pedido;
    }
}
