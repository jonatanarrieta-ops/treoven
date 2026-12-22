using Ledger.Application.Productos;
using Ledger.Domain.Common;
using Ledger.Domain.Configuracion;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;

namespace Ledger.Application.Tests.Dobles;

internal sealed class ProductosEnMemoria : IProductoRepository
{
    private readonly Dictionary<Guid, Producto> _productos = [];

    public List<MovimientoInventario> Movimientos { get; } = [];

    public HashSet<Guid> ConHistorial { get; } = [];

    public bool FallarAlGuardar { get; set; }

    public Producto Unico => _productos.Values.Single();

    public Task<IReadOnlyList<ProductoResumen>> ListarActivosAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ProductoResumen>>(
            [.. _productos.Values.Where(p => p.Activo).Select(p => new ProductoResumen(
                p.Id, p.Codigo, p.Nombre, null, p.Costo.Valor, p.PrecioVenta.Valor, p.StockActual, p.StockMinimo,
                p.ImagenId, p.Activo))]);

    public Task<ProductoDetalle?> ObtenerDetalleAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(_productos.GetValueOrDefault(id) is { } p
            ? new ProductoDetalle(p.Id, p.Codigo, p.Nombre, p.CategoriaId, null, p.Costo.Valor, p.PrecioVenta.Valor,
                p.StockActual, p.StockMinimo, p.ImagenId, p.Activo, !ConHistorial.Contains(id))
            : null);

    public Task<Producto?> ObtenerAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(_productos.GetValueOrDefault(id));

    public Task<bool> ExisteCodigoAsync(string codigo, Guid? exceptoId, CancellationToken cancellationToken) =>
        Task.FromResult(_productos.Values.Any(p =>
            p.Id != exceptoId && string.Equals(p.Codigo, codigo, StringComparison.OrdinalIgnoreCase)));

    public Task<bool> TieneHistorialAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(ConHistorial.Contains(id));

    public Task AgregarAsync(Producto producto, MovimientoInventario? stockInicial, CancellationToken cancellationToken)
    {
        FallarSiCorresponde();
        _productos[producto.Id] = producto;
        if (stockInicial is not null)
        {
            Movimientos.Add(stockInicial);
        }

        return Task.CompletedTask;
    }

    public Task ActualizarAsync(Producto producto, MovimientoInventario? ajusteDeCosto, CancellationToken cancellationToken)
    {
        FallarSiCorresponde();
        _productos[producto.Id] = producto;
        if (ajusteDeCosto is not null)
        {
            Movimientos.Add(ajusteDeCosto);
        }

        return Task.CompletedTask;
    }

    public Task EliminarAsync(Producto producto, CancellationToken cancellationToken)
    {
        _productos.Remove(producto.Id);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<OpcionDeLista>> ListarCategoriasActivasAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<OpcionDeLista>>([new(Guid.CreateVersion7(), "Libretas")]);

    public List<Categoria> Categorias { get; } = [];

    public Task<IReadOnlyList<Categoria>> ListarTodasLasCategoriasAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Categoria>>([.. Categorias]);

    // Como la base: agregar una que ya está o actualizar una que no está falla.
    public Task AgregarCategoriaAsync(Categoria categoria, CancellationToken cancellationToken)
    {
        if (Categorias.Any(c => c.Id == categoria.Id))
        {
            throw new InvalidOperationException("La categoría ya está guardada.");
        }

        Categorias.Add(categoria);
        return Task.CompletedTask;
    }

    public Task ActualizarCategoriaAsync(Categoria categoria, CancellationToken cancellationToken)
    {
        int indice = Categorias.FindIndex(c => c.Id == categoria.Id);
        if (indice < 0)
        {
            throw new InvalidOperationException("La categoría no existe.");
        }

        Categorias[indice] = categoria;
        return Task.CompletedTask;
    }

    private void FallarSiCorresponde()
    {
        if (FallarAlGuardar)
        {
            throw new InvalidOperationException("Falla simulada de la base de datos.");
        }
    }
}

internal sealed class AlmacenDeImagenesFalso : IAlmacenDeImagenes
{
    private int _contador;

    public List<string> Guardadas { get; } = [];

    public List<string> Eliminadas { get; } = [];

    public Task<Resultado<string>> GuardarAsync(string rutaOrigen, CancellationToken cancellationToken)
    {
        if (rutaOrigen.EndsWith(".txt", StringComparison.Ordinal))
        {
            return Task.FromResult(Resultado.Fallo<string>("El archivo no es una imagen válida."));
        }

        string id = $"img{++_contador}";
        Guardadas.Add(id);
        return Task.FromResult(Resultado.Exito(id));
    }

    public void Eliminar(string imagenId) => Eliminadas.Add(imagenId);

    public string RutaDetalle(string imagenId) => imagenId;

    public string RutaMiniatura(string imagenId) => imagenId;
}

internal sealed class BodegaFalsa : IConsultaDeBodega
{
    public DateOnly? Hoy { get; private set; }

    public IReadOnlyList<ProductoEnBodega> Productos { get; set; } = [];

    public Task<IReadOnlyList<ProductoEnBodega>> ListarAsync(DateOnly hoy, CancellationToken cancellationToken)
    {
        Hoy = hoy;
        return Task.FromResult(Productos);
    }
}
