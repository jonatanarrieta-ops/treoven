using Treoven.Application.Productos;
using Treoven.Application.Ventas;
using Treoven.Desktop.Ventas.Vender;
using Treoven.Domain.Common;

namespace Treoven.Desktop.Tests.Ventas.Vender;

internal static class EnVitrina
{
    public static ProductoEnVitrina Crear(
        string nombre = "Libreta larga",
        decimal precio = 48_000m,
        int stock = 3,
        int? minimo = null,
        decimal costo = 14_900m,
        Guid? id = null) =>
        new(new ProductoResumen(id ?? Guid.CreateVersion7(), null, nombre, null, costo, precio, stock, minimo, null, true), null);
}

internal sealed class VentasFalsas : IServicioDeVentas
{
    public static readonly Guid VentaSiete = Guid.CreateVersion7();
    public static readonly Guid Efectivo = Guid.CreateVersion7();
    public static readonly Guid Transferencia = Guid.CreateVersion7();
    public static readonly CanalResumen Tienda = new(Guid.CreateVersion7(), "Tienda física", false);
    public static readonly CanalResumen WhatsApp = new(Guid.CreateVersion7(), "WhatsApp", true);

    public OpcionesDeVenta Opciones { get; set; } = new(
        [Tienda, WhatsApp],
        [new OpcionDeLista(Efectivo, "Efectivo"), new OpcionDeLista(Transferencia, "Transferencia")],
        [new ClienteResumen(Guid.CreateVersion7(), "Laura", "3001234567")]);

    public NuevaVenta? Registrada { get; private set; }

    public int Llamadas { get; private set; }

    public string? Error { get; set; }

    public string? ErrorAlRevisar { get; set; }

    public int Revisadas { get; private set; }

    public Task Registro { get; set; } = Task.CompletedTask;

    public Task Lectura { get; set; } = Task.CompletedTask;

    public Action<NuevaVenta> AlRegistrar { get; set; } = _ => { };

    public async Task<OpcionesDeVenta> ObtenerOpcionesAsync(CancellationToken cancellationToken = default)
    {
        await Lectura;
        return Opciones;
    }

    public Task<Resultado> RevisarAsync(NuevaVenta datos, CancellationToken cancellationToken = default)
    {
        Revisadas++;
        return Task.FromResult(ErrorAlRevisar is null ? Resultado.Exito() : Resultado.Fallo(ErrorAlRevisar));
    }

    public async Task<Resultado<VentaRegistrada>> RegistrarAsync(NuevaVenta datos, CancellationToken cancellationToken = default)
    {
        Llamadas++;
        await Registro;
        if (Error is not null)
        {
            return Resultado.Fallo<VentaRegistrada>(Error);
        }

        Registrada = datos;
        AlRegistrar(datos);
        return Resultado.Exito(new VentaRegistrada(VentaSiete, 7));
    }

    public Task<Resultado> AnularAsync(Guid id, string? motivo, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<Resultado> CorregirComisionAsync(Guid id, decimal? porcentaje, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<Resultado> EditarAsync(Guid id, DatosDeVentaEditados datos, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}

internal sealed class ProductosFalsos : IServicioDeProductos
{
    public static readonly Guid Libreta = Guid.CreateVersion7();
    public static readonly Guid Termo = Guid.CreateVersion7();

    public List<ProductoResumen> Todos { get; } =
    [
        new(Libreta, "LIB-01", "Libreta larga", "Libretas", 14_900m, 48_000m, 3, null, null, true),
        new(Termo, "TER-01", "Termo nylon", "Termos", 7_000m, 18_000m, 5, null, "abc", true),
    ];

    public List<OpcionDeLista> Categorias { get; } = [new(Guid.CreateVersion7(), "Libretas"), new(Guid.CreateVersion7(), "Termos")];

    public void CambiarStock(Guid id, int stock)
    {
        int indice = Todos.FindIndex(p => p.Id == id);
        Todos[indice] = Todos[indice] with { StockActual = stock };
    }

    public List<ProductoEnBodega> Bodega { get; } = [];

    public TaskCompletionSource? Espera { get; set; }

    public async Task<IReadOnlyList<ProductoEnBodega>> ListarBodegaAsync(CancellationToken cancellationToken = default)
    {
        List<ProductoEnBodega> leidos = [.. Bodega];
        if (Espera is { } espera)
        {
            await espera.Task;
        }

        return leidos;
    }

    public Task<IReadOnlyList<ProductoResumen>> ListarActivosAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ProductoResumen>>([.. Todos]);

    public Task<IReadOnlyList<OpcionDeLista>> ListarCategoriasAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OpcionDeLista>>([.. Categorias]);

    public Task<Resultado<OpcionDeLista>> CrearCategoriaAsync(string? nombre, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public Task<ProductoDetalle?> ObtenerAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Todos.Where(p => p.Id == id).Select(p => new ProductoDetalle(
            p.Id, p.Codigo, p.Nombre, Categorias.Single(c => c.Nombre == p.Categoria).Id, p.Categoria, p.Costo, p.PrecioVenta,
            p.StockActual, p.StockMinimo, p.ImagenId, p.Activo, PuedeEliminarse: true)).SingleOrDefault());

    public Task<Resultado<Guid>> CrearAsync(ProductoEditado datos, int stockInicial, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public Task<Resultado> EditarAsync(Guid id, ProductoEditado datos, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public Task<Resultado> EliminarAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public Task<Resultado<string>> PrepararImagenAsync(string rutaOrigen, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public void DescartarImagen(string imagenId) => throw new NotSupportedException();
}

internal sealed class ImagenesFalsas : IAlmacenDeImagenes
{
    public Task<Resultado<string>> GuardarAsync(string rutaOrigen, CancellationToken cancellationToken) => throw new NotSupportedException();

    public void Eliminar(string imagenId) => throw new NotSupportedException();

    public string RutaDetalle(string imagenId) => $"detalle/{imagenId}.jpg";

    public string RutaMiniatura(string imagenId) => $"miniaturas/{imagenId}.jpg";
}
