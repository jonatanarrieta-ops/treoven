namespace Treoven.Domain.Configuracion;

public sealed class MetodoPago(string nombre, int orden, bool esEfectivo) : ElementoDeCatalogo(nombre, orden)
{
    public bool EsEfectivo { get; private set; } = esEfectivo;

    public void MarcarComoEfectivo(bool esEfectivo) => EsEfectivo = esEfectivo;
}
