namespace Ivranoq.Desktop.Ventas;

public sealed record VentaElegida(Guid Id, int Numero);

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
