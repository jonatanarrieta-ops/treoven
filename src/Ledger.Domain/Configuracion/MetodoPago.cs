namespace Ledger.Domain.Configuracion;

public sealed class MetodoPago(string nombre, int orden, bool esEfectivo) : ElementoDeCatalogo(nombre, orden)
{
    // Lo que se paga así va al cajón. Vale para los pagos siguientes: cada pago guarda la marca que había.
    public bool EsEfectivo { get; private set; } = esEfectivo;

    public void MarcarComoEfectivo(bool esEfectivo) => EsEfectivo = esEfectivo;
}
