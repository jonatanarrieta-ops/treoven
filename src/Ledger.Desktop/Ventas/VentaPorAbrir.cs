namespace Ledger.Desktop.Ventas;

// Otra pantalla (Clientes) pide que "Ver ventas" se abra con una venta elegida. Se toma una sola vez.
public sealed class VentaPorAbrir
{
    private int? _id;

    public void Pedir(int ventaId) => _id = ventaId;

    public int? Tomar()
    {
        int? id = _id;
        _id = null;
        return id;
    }
}
