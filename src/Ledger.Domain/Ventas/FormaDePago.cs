namespace Ledger.Domain.Ventas;

// El pago guarda si el método iba al cajón: cambiar la marca en Ajustes no altera los días pasados (ADR-0013).
public sealed record FormaDePago(Guid MetodoPagoId, bool EnEfectivo);
