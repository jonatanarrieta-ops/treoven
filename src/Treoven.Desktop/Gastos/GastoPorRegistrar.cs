namespace Treoven.Desktop.Gastos;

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
