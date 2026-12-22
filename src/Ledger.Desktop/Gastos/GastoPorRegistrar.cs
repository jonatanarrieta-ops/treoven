namespace Ledger.Desktop.Gastos;

// Inicio pide que "Gastos" se abra lista para escribir uno. Se toma una sola vez.
public sealed class GastoPorRegistrar
{
    private bool _pedido;

    public void Pedir() => _pedido = true;

    public bool Tomar()
    {
        bool pedido = _pedido;
        _pedido = false;
        return pedido;
    }
}
