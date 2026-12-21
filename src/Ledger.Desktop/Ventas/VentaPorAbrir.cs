namespace Ledger.Desktop.Ventas;

// Otra pantalla (Clientes) pide que "Ver ventas" se abra con una venta elegida. Se toma una sola vez.
public sealed class VentaPorAbrir
{
    private Guid? _id;

    public void Pedir(Guid ventaId) => _id = ventaId;

    public Guid? Tomar()
    {
        Guid? id = _id;
        _id = null;
        return id;
    }
}
