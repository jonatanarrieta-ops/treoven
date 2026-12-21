using Ledger.Application.Productos;
using Ledger.Domain.Compras;
using Ledger.Domain.Gastos;

namespace Ledger.Application.Gastos;

public sealed record GastoEditado(
    TipoGasto Tipo, string? Concepto, DateOnly Fecha, decimal Valor, string? Proveedor, string? Contacto, string? Nota);

// Tipo nulo = fijos y variables. Texto = parte del concepto o del proveedor.
public sealed record FiltroGastos(
    string? Texto = null, TipoGasto? Tipo = null, DateOnly? Desde = null, DateOnly? Hasta = null);

public sealed record GastoResumen(
    Guid Id, TipoGasto Tipo, string Concepto, DateOnly Fecha, decimal Valor, string? Proveedor, string? Contacto, string? Nota);

public sealed record ResultadoDeGastos(IReadOnlyList<GastoResumen> Gastos, decimal TotalFijos, decimal TotalVariables)
{
    public decimal Total => TotalFijos + TotalVariables;
}

public interface IGastoRepository
{
    Task<ResultadoDeGastos> BuscarAsync(FiltroGastos filtro, CancellationToken cancellationToken);

    // Conceptos y proveedores ya usados, para sugerirlos al escribir.
    Task<IReadOnlyList<string>> ListarConceptosAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<OpcionDeLista>> ListarProveedoresAsync(CancellationToken cancellationToken);

    Task<Proveedor?> BuscarProveedorAsync(string nombreBusqueda, CancellationToken cancellationToken);

    Task<Gasto?> ObtenerAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Gasto>> ListarFijosAsync(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken);

    Task AgregarAsync(IReadOnlyCollection<Gasto> gastos, CancellationToken cancellationToken);

    Task ActualizarAsync(Gasto gasto, CancellationToken cancellationToken);

    Task EliminarAsync(Gasto gasto, CancellationToken cancellationToken);
}
