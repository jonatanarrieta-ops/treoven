using Ivranoq.Domain.Common;

namespace Ivranoq.Domain.Caja;

public enum RubroDeCaja
{
    Ventas = 1,
    Abonos = 2,
    Gastos = 3,
    Entradas = 4,
    Retiros = 5,
    Devoluciones = 6,
}

// El valor de lo que sale del cajón es negativo.
public sealed record HechoDeCaja(
    DateTime Momento, RubroDeCaja Rubro, Money Valor, bool EsAnulacion = false, int? NumeroDeVenta = null, string? Detalle = null);
