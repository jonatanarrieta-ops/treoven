using Ivranoq.Application.Productos;
using Ivranoq.Domain.Common;

namespace Ivranoq.Desktop.Tests.Productos;

internal sealed class EdicionDeProductosFalsa : IServicioDeProductos
{
    public static readonly Guid Libretas = Guid.CreateVersion7();
    public static readonly Guid Termos = Guid.CreateVersion7();
    public static readonly Guid Marcadores = Guid.CreateVersion7();

    private int _imagenes;

    public (ProductoEditado Datos, int Stock)? Creado { get; private set; }

    public (Guid Id, ProductoEditado Datos)? Editado { get; private set; }

    public bool Existe { get; set; } = true;

    public Guid? Eliminado { get; private set; }

    public string? ErrorAlGuardar { get; set; }

    public List<string> Descartadas { get; } = [];

    public Task<IReadOnlyList<ProductoEnBodega>> ListarBodegaAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<IReadOnlyList<ProductoResumen>> ListarActivosAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<ProductoDetalle?> ObtenerAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult<ProductoDetalle?>(!Existe ? null : new ProductoDetalle(
            id, "LIB-01", "Libreta larga con pasta", Libretas, "Libretas", 14_900m, 35_000m, 9, 2, "imgExistente", true, true));

    public Task<Resultado<Guid>> CrearAsync(ProductoEditado datos, int stockInicial, CancellationToken cancellationToken = default)
    {
        if (ErrorAlGuardar is not null)
        {
            return Task.FromResult(Resultado.Fallo<Guid>(ErrorAlGuardar));
        }

        Creado = (datos, stockInicial);
        return Task.FromResult(Resultado.Exito(Guid.CreateVersion7()));
    }

    public Task<Resultado> EditarAsync(Guid id, ProductoEditado datos, CancellationToken cancellationToken = default)
    {
        Editado = (id, datos);
        return Task.FromResult(Resultado.Exito());
    }

    public Task<Resultado> EliminarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Eliminado = id;
        return Task.FromResult(Resultado.Exito());
    }

    public Task<IReadOnlyList<OpcionDeLista>> ListarCategoriasAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OpcionDeLista>>([new(Libretas, "Libretas"), new(Termos, "Termos")]);

    public Task<Resultado<OpcionDeLista>> CrearCategoriaAsync(string? nombre, CancellationToken cancellationToken = default) =>
        Task.FromResult(string.IsNullOrWhiteSpace(nombre)
            ? Resultado.Fallo<OpcionDeLista>("Escriba el nombre de la categoría.")
            : Resultado.Exito(new OpcionDeLista(Marcadores, nombre.Trim())));

    public TaskCompletionSource? PreparacionPendiente { get; set; }

    public async Task<Resultado<string>> PrepararImagenAsync(string rutaOrigen, CancellationToken cancellationToken = default)
    {
        await (PreparacionPendiente?.Task ?? Task.CompletedTask);
        return rutaOrigen.EndsWith(".txt", StringComparison.Ordinal)
            ? Resultado.Fallo<string>("El archivo no es una imagen válida.")
            : Resultado.Exito($"img{++_imagenes}");
    }

    public void DescartarImagen(string imagenId) => Descartadas.Add(imagenId);
}

internal sealed class RutasFalsas : IAlmacenDeImagenes
{
    public Task<Resultado<string>> GuardarAsync(string rutaOrigen, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public void Eliminar(string imagenId) => throw new NotSupportedException();

    public string RutaDetalle(string imagenId) => $"detalle/{imagenId}";

    public string RutaMiniatura(string imagenId) => $"miniatura/{imagenId}";
}
