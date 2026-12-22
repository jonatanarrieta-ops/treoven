using Ledger.Domain.Common;

namespace Ledger.Domain.Caja;

public enum RubroDeCaja
{
    Ventas = 1,
    Abonos = 2,
    Gastos = 3,
    Entradas = 4,
    Retiros = 5,
    Devoluciones = 6,
}

// Algo que movió el cajón. El valor ya trae su signo: lo que sale es negativo. Detalle: cliente, concepto o motivo.
public sealed record HechoDeCaja(
    DateTime Momento, RubroDeCaja Rubro, Money Valor, bool EsAnulacion = false, int? NumeroDeVenta = null, string? Detalle = null);
