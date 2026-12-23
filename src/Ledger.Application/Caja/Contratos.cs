using Ledger.Domain.Caja;
using Ledger.Domain.Common;

namespace Ledger.Application.Caja;

public sealed record OtroPago(string Metodo, decimal Valor);

// Una caja, abierta o cerrada. Cuenta: la guardada si está cerrada; la de este momento si está abierta.
// CuentaCorregida: solo si está cerrada y algo de ese día cambió después (ADR-0013).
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
    // En pesos enteros, como al cerrar. Negativa si falta plata; nula si la caja sigue abierta.
    public decimal? Diferencia => Contado is decimal contado ? Cuenta.DiferenciaCon(Money.De(contado)).Valor : null;

    // Lo corregido después de cerrar deja el mismo "debía haber".
    public bool CambioSinMoverElTotal =>
        CuentaCorregida is { } corregida && corregida.Esperado.EnPesos() == Cuenta.Esperado.EnPesos();
}

// Efectivo: lo cobrado ese día en ventas y abonos, sin lo que se anuló el mismo día. Cobros: cuántos fueron.
public sealed record DiaSinCaja(DateOnly Dia, decimal Efectivo, int Cobros);

// Las dos listas van de lo más reciente a lo más antiguo.
public sealed record HistorialDeCaja(IReadOnlyList<DiaDeCaja> Dias, IReadOnlyList<DiaSinCaja> SinCaja);

// SinCerrar: la más antigua de otro día. Hechos: los de hoy, del más reciente al más antiguo, haya caja o no.
// OtrosPagos: los de hoy por método, sin los anulados hoy, de mayor a menor.
public sealed record EstadoDeCaja(
    DateOnly Hoy,
    DiaDeCaja? DeHoy,
    DiaDeCaja? SinCerrar,
    IReadOnlyList<HechoDeCaja> Hechos,
    IReadOnlyList<OtroPago> OtrosPagos,
    decimal? BaseSugerida)
{
    // Sin la plata con la que se empezó.
    public decimal EfectivoDeHoy => Hechos.Sum(h => h.Valor.Valor);

    // Lo que entró, menos lo que salió, después de cerrar la de hoy, en pesos enteros. Corregir un pago o un gasto de antes no
    // cuenta: del cajón no salió nada (ADR-0013).
    public decimal EfectivoTrasElCierre =>
        Money.De(Hechos.Where(h => h.Momento > DeHoy?.Cerrada).Sum(h => h.Valor.Valor)).EnPesos().Valor;

    // Lo contado al cerrar la de hoy y lo que entró o salió después; nulo si no está cerrada. Lo que faltaba o sobraba sigue igual.
    public decimal? EnElCajon => DeHoy?.Contado + EfectivoTrasElCierre;

    // Lo que entró, menos lo que salió, después del día de SinCerrar y hasta hoy: también está en el cajón y no es de esa caja.
    // Cero si no hay ninguna sin cerrar.
    public decimal EfectivoDespues { get; init; }
}

public interface ICajaRepository
{
    Task<CajaDiaria?> ObtenerAsync(Guid id, CancellationToken cancellationToken);

    Task<CajaDiaria?> DelDiaAsync(DateOnly dia, CancellationToken cancellationToken);

    // La más antigua.
    Task<CajaDiaria?> SinCerrarAntesDeAsync(DateOnly dia, CancellationToken cancellationToken);

    Task<CajaDiaria?> UltimaAsync(CancellationToken cancellationToken);

    Task<DateOnly?> PrimerDiaAsync(CancellationToken cancellationToken);

    // De la más reciente a la más antigua.
    Task<IReadOnlyList<CajaDiaria>> ListarAsync(DateOnly? desde, DateOnly? hasta, CancellationToken cancellationToken);

    Task AgregarAsync(CajaDiaria caja, CancellationToken cancellationToken);

    Task ActualizarAsync(CajaDiaria caja, CancellationToken cancellationToken);
}

// Pagos, devoluciones y gastos de caja. Los movimientos los pone la propia caja.
public interface IConsultaDeCaja
{
    // Sin un orden definido.
    Task<IReadOnlyList<HechoDeCaja>> LeerHechosAsync(DateOnly? desde, DateOnly? hasta, CancellationToken cancellationToken);

    Task<IReadOnlyList<OtroPago>> LeerOtrosPagosAsync(DateOnly dia, CancellationToken cancellationToken);

    // Vigentes o anuladas.
    Task<bool> HayVentasAsync(DateOnly dia, CancellationToken cancellationToken);
}
