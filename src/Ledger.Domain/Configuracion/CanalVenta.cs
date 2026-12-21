namespace Ledger.Domain.Configuracion;

public sealed class CanalVenta(string nombre, int orden, bool esVirtual) : ElementoDeCatalogo(nombre, orden)
{
    // Lo usa el gráfico de ventas físicas vs. virtuales del balance.
    public bool EsVirtual { get; private set; } = esVirtual;

    public void MarcarComoVirtual(bool esVirtual) => EsVirtual = esVirtual;
}
