namespace Ledger.Domain.Ventas;

// EnEfectivo: si el método iba al cajón en ese momento. El pago lo guarda, así que cambiar la marca en Ajustes no altera
// los días pasados (ADR-0013).
public sealed record FormaDePago(Guid MetodoPagoId, bool EnEfectivo);
