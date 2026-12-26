using Treoven.Application.Productos;
using Treoven.Domain.Compras;
using Treoven.Domain.Gastos;

namespace Treoven.Application.Gastos;

public sealed record GastoEditado(
    TipoGasto Tipo, string? Concepto, DateOnly Fecha, decimal Valor, string? Proveedor, string? Nota, bool DeCaja);

public sealed record FiltroGastos(string? Texto = null, DateOnly? Desde = null, DateOnly? Hasta = null);

public sealed record GastoResumen(
    Guid Id, TipoGasto Tipo, string Concepto, DateOnly Fecha, decimal Valor, string? Proveedor, string? Nota,
    bool DeCaja, DateTime Registrado);

public sealed record ResultadoDeGastos(IReadOnlyList<GastoResumen> Gastos, decimal TotalFijos, decimal TotalVariables)
{
    public decimal Total => TotalFijos + TotalVariables;
}

public sealed record FijoQueFalta(string Concepto, DateOnly Fecha, decimal Valor, string? Proveedor, string? Nota);

public interface IGastoRepository
{
    Task<ResultadoDeGastos> BuscarAsync(FiltroGastos filtro, CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> ListarConceptosAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<OpcionDeLista>> ListarProveedoresAsync(CancellationToken cancellationToken);

    Task<Proveedor?> BuscarProveedorAsync(string nombreBusqueda, CancellationToken cancellationToken);

    Task<Gasto?> ObtenerAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Gasto>> ListarAsync(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken);

    Task AgregarAsync(Gasto gasto, CancellationToken cancellationToken);

    Task ActualizarAsync(Gasto gasto, CancellationToken cancellationToken);

    Task EliminarAsync(Gasto gasto, CancellationToken cancellationToken);
}
