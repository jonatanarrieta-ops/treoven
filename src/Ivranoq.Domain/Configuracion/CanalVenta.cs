namespace Ivranoq.Domain.Configuracion;

public sealed class CanalVenta(string nombre, int orden, bool esVirtual) : ElementoDeCatalogo(nombre, orden)
{
    public bool EsVirtual { get; private set; } = esVirtual;

    public void MarcarComoVirtual(bool esVirtual) => EsVirtual = esVirtual;
}
