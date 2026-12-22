using Ledger.Domain.Balance;

namespace Ledger.Application.Balance;

public sealed record MontoPorEtiqueta(string Etiqueta, decimal Monto);

public sealed record VentasPorCanal(string Canal, bool EsVirtual, decimal Monto);

public sealed record VentasDelDia(DateOnly Dia, decimal Monto);

// Todo lo que el balance necesita de un periodo, ya sumado por la base de datos.
public sealed record DatosDelPeriodo(
    IndicadoresDeBalance Indicadores,
    IReadOnlyList<MontoPorEtiqueta> DineroPorMetodo,
    IReadOnlyList<VentasPorCanal> PorCanal,
    IReadOnlyList<VentasDelDia> PorDia,
    IReadOnlyList<MontoPorEtiqueta> PorCategoria);

// Lo que se muestra: los indicadores y la utilidad anterior van en pesos enteros (IndicadoresDeBalance.EnPesos).
public sealed record BalanceDelPeriodo(
    DateOnly Desde,
    DateOnly Hasta,
    DatosDelPeriodo Datos,
    DateOnly DesdeAnterior,
    DateOnly HastaAnterior,
    decimal UtilidadAnterior,
    bool AnteriorTieneDatos,
    bool YaGuardado);

// La copia guardada es exacta; aquí, en la lista, va en pesos enteros como el balance que se ve.
public sealed record BalanceResumen(
    Guid Id, DateOnly Desde, DateOnly Hasta, DateTime FechaGuardado, decimal VentasBrutas, decimal UtilidadNeta);

public interface IConsultaDeBalance
{
    Task<DatosDelPeriodo> CalcularAsync(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken);

    // Solo la utilidad: para comparar con el periodo anterior sin traer gráficas.
    Task<IndicadoresDeBalance> CalcularIndicadoresAsync(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken);
}

public interface IBalanceRepository
{
    Task<IReadOnlyList<BalanceResumen>> ListarAsync(CancellationToken cancellationToken);

    Task<bool> ExisteAsync(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken);

    Task AgregarAsync(BalanceGuardado balance, CancellationToken cancellationToken);

    Task<bool> EliminarAsync(Guid id, CancellationToken cancellationToken);
}
