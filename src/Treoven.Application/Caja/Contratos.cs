using Treoven.Domain.Caja;
using Treoven.Domain.Common;

namespace Treoven.Application.Caja;

public sealed record OtroPago(string Metodo, decimal Valor);

// Cuenta es la que se guardó al cerrar. CuentaCorregida es la de ahora, si algo de ese día cambió después (ADR-0013).
public sealed record DiaDeCaja(
    Guid Id,
    DateOnly Dia,
    DateTime Abierta,
    DateTime? Cerrada,
    decimal? Contado,
    string? Nota,
    CuentaDeCaja Cuenta,
    CuentaDeCaja? CuentaCorregida)
{
    public decimal? Diferencia => Contado is decimal contado ? Cuenta.DiferenciaCon(Money.De(contado)).Valor : null;

    public bool CambioSinMoverElTotal =>
        CuentaCorregida is { } corregida && corregida.Esperado.EnPesos() == Cuenta.Esperado.EnPesos();
}

public sealed record DiaSinCaja(DateOnly Dia, decimal Efectivo, int Cobros);

public sealed record HistorialDeCaja(IReadOnlyList<DiaDeCaja> Dias, IReadOnlyList<DiaSinCaja> SinCaja);

public sealed record EstadoDeCaja(
    DateOnly Hoy,
    DiaDeCaja? DeHoy,
    DiaDeCaja? SinCerrar,
    IReadOnlyList<HechoDeCaja> Hechos,
    IReadOnlyList<OtroPago> OtrosPagos,
    decimal? BaseSugerida)
{
    public decimal EfectivoDeHoy => Hechos.Sum(h => h.Valor.Valor);

    // Corregir un pago o un gasto de antes no cuenta, porque del cajón no salió nada (ADR-0013).
    public decimal EfectivoTrasElCierre =>
        Money.De(Hechos.Where(h => h.Momento > DeHoy?.Cerrada).Sum(h => h.Valor.Valor)).EnPesos().Valor;

    public decimal? EnElCajon => DeHoy?.Contado + EfectivoTrasElCierre;

    public decimal EfectivoDespuesDeSinCerrar { get; init; }
}

public interface ICajaRepository
{
    Task<CajaDiaria?> ObtenerAsync(Guid id, CancellationToken cancellationToken);

    Task<CajaDiaria?> DelDiaAsync(DateOnly dia, CancellationToken cancellationToken);

    Task<CajaDiaria?> SinCerrarAntesDeAsync(DateOnly dia, CancellationToken cancellationToken);

    Task<CajaDiaria?> UltimaHastaAsync(DateOnly dia, CancellationToken cancellationToken);

    Task<DateOnly?> PrimerDiaAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<CajaDiaria>> ListarAsync(DateOnly? desde, DateOnly? hasta, CancellationToken cancellationToken);

    Task AgregarAsync(CajaDiaria caja, CancellationToken cancellationToken);

    Task ActualizarAsync(CajaDiaria caja, CancellationToken cancellationToken);
}

// Los movimientos no vienen aquí porque los tiene la propia caja.
public interface IConsultaDeCaja
{
    Task<IReadOnlyList<HechoDeCaja>> LeerHechosAsync(DateOnly? desde, DateOnly? hasta, CancellationToken cancellationToken);

    Task<IReadOnlyList<OtroPago>> LeerOtrosPagosAsync(DateOnly dia, CancellationToken cancellationToken);

    // También cuentan las anuladas.
    Task<bool> HuboVentasAsync(DateOnly dia, CancellationToken cancellationToken);
}
