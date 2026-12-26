namespace Ivranoq.Domain.Ventas;

// El pago guarda si el método iba al cajón, para que cambiar la marca en Ajustes no altere los días pasados (ADR-0013).
public sealed record FormaDePago(Guid MetodoPagoId, bool EnEfectivo);
