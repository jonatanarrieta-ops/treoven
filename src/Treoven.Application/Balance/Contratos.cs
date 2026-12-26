using Treoven.Domain.Balance;

namespace Treoven.Application.Balance;

public sealed record MontoPorEtiqueta(string Etiqueta, decimal Monto);

public sealed record VentasDelDia(DateOnly Dia, decimal Monto);

public sealed record DatosDelPeriodo(
    IndicadoresDeBalance Indicadores,
    IReadOnlyList<MontoPorEtiqueta> DineroPorMetodo,
    IReadOnlyList<MontoPorEtiqueta> PorCanal,
    IReadOnlyList<VentasDelDia> PorDia,
    IReadOnlyList<MontoPorEtiqueta> PorCategoria);

public sealed record BalanceDelPeriodo(
    DateOnly Desde,
    DateOnly Hasta,
    DatosDelPeriodo Datos,
    DateOnly DesdeAnterior,
    DateOnly HastaAnterior,
    decimal UtilidadAnterior,
    bool AnteriorTieneDatos);

public sealed record BalanceResumen(
    Guid Id, DateOnly Desde, DateOnly Hasta, DateTime FechaGuardado, decimal UtilidadNeta);

public interface IConsultaDeBalance
{
    Task<DatosDelPeriodo> CalcularAsync(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken);

    Task<IndicadoresDeBalance> CalcularIndicadoresAsync(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken);
}

public interface IBalanceRepository
{
    Task<IReadOnlyList<BalanceResumen>> ListarAsync(CancellationToken cancellationToken);

    Task<bool> ExisteAsync(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken);

    Task AgregarAsync(BalanceGuardado balance, CancellationToken cancellationToken);

    Task<bool> EliminarAsync(Guid id, CancellationToken cancellationToken);
}
