using Ledger.Domain.Common;
using Ledger.Domain.Configuracion;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;

namespace Ledger.Application.Productos;

public sealed record ProductoResumen(
    Guid Id,
    string? Codigo,
    string Nombre,
    string? Categoria,
    decimal Costo,
    decimal PrecioVenta,
    int StockActual,
    int? StockMinimo,
    string? ImagenId,
    bool Activo)
{
    public bool PrecioMenorQueCosto => Producto.EsPrecioMenorQueCosto(Money.De(Costo), Money.De(PrecioVenta));

    public bool StockBajo => Producto.EsStockBajo(StockActual, StockMinimo);

    // Lo agotado hay que reponerlo aunque no tenga mínimo.
    public bool PorReponer => StockBajo || StockActual <= 0;
}

// Lo que se ve de un producto en una fila de Ventas o de Compras.
public sealed record ProductoDeMuestra(string Nombre, string? ImagenId);

public sealed record ProductoDetalle(
    Guid Id,
    string? Codigo,
    string Nombre,
    Guid? CategoriaId,
    decimal Costo,
    decimal PrecioVenta,
    int StockActual,
    int? StockMinimo,
    string? ImagenId,
    bool Activo,
    bool PuedeEliminarse);

public sealed record ProductoEditado(
    string? Codigo,
    string? Nombre,
    Guid? CategoriaId,
    decimal Costo,
    decimal PrecioVenta,
    int? StockMinimo,
    bool Activo = true,
    string? ImagenNueva = null,
    bool QuitarImagen = false);

public sealed record OpcionDeLista(Guid Id, string Nombre);

public interface IProductoRepository
{
    // Por nombre.
    Task<IReadOnlyList<ProductoResumen>> ListarActivosAsync(CancellationToken cancellationToken);

    Task<ProductoDetalle?> ObtenerDetalleAsync(Guid id, CancellationToken cancellationToken);

    Task<Producto?> ObtenerAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> ExisteCodigoAsync(string codigo, Guid? exceptoId, CancellationToken cancellationToken);

    // Historial = ventas, compras o ajustes de unidades. El stock inicial y los cambios de precio real no cuentan.
    Task<bool> TieneHistorialAsync(Guid id, CancellationToken cancellationToken);

    Task AgregarAsync(Producto producto, MovimientoInventario? stockInicial, CancellationToken cancellationToken);

    Task ActualizarAsync(Producto producto, MovimientoInventario? ajusteDeCosto, CancellationToken cancellationToken);

    Task EliminarAsync(Producto producto, CancellationToken cancellationToken);

    Task<IReadOnlyList<OpcionDeLista>> ListarCategoriasActivasAsync(CancellationToken cancellationToken);

    // Todas, también las desactivadas, para no crear una categoría repetida.
    Task<IReadOnlyList<Categoria>> ListarTodasLasCategoriasAsync(CancellationToken cancellationToken);

    Task AgregarCategoriaAsync(Categoria categoria, CancellationToken cancellationToken);

    Task ActualizarCategoriaAsync(Categoria categoria, CancellationToken cancellationToken);
}

public interface IAlmacenDeImagenes
{
    Task<Resultado<string>> GuardarAsync(string rutaOrigen, CancellationToken cancellationToken);

    void Eliminar(string imagenId);

    string RutaDetalle(string imagenId);

    string RutaMiniatura(string imagenId);
}
