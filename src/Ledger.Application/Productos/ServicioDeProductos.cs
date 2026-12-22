using Ledger.Domain.Common;
using Ledger.Domain.Configuracion;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;

namespace Ledger.Application.Productos;

public interface IServicioDeProductos
{
    // La bodega completa, también los inactivos, con lo vendido de cada producto.
    Task<IReadOnlyList<ProductoEnBodega>> ListarBodegaAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductoResumen>> ListarActivosAsync(CancellationToken cancellationToken = default);

    Task<ProductoDetalle?> ObtenerAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Resultado<Guid>> CrearAsync(
        ProductoEditado datos, int stockInicial, CancellationToken cancellationToken = default);

    Task<Resultado> EditarAsync(Guid id, ProductoEditado datos, CancellationToken cancellationToken = default);

    Task<Resultado> EliminarAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OpcionDeLista>> ListarCategoriasAsync(CancellationToken cancellationToken = default);

    // Si ya existe (sin importar tildes ni mayúsculas) devuelve esa, y la reactiva si estaba desactivada.
    Task<Resultado<OpcionDeLista>> CrearCategoriaAsync(string? nombre, CancellationToken cancellationToken = default);

    // La imagen se procesa apenas se elige: la vista previa muestra cómo quedará y un archivo inválido se avisa
    // de inmediato. Si al final no se guarda el producto, hay que descartarla.
    Task<Resultado<string>> PrepararImagenAsync(string rutaOrigen, CancellationToken cancellationToken = default);

    void DescartarImagen(string imagenId);
}

public sealed class ServicioDeProductos(
    IProductoRepository repositorio, IConsultaDeBodega bodega, IAlmacenDeImagenes imagenes, TimeProvider reloj) : IServicioDeProductos
{
    private const string NoExiste = "El producto no existe.";

    public Task<IReadOnlyList<ProductoEnBodega>> ListarBodegaAsync(CancellationToken cancellationToken = default) =>
        bodega.ListarAsync(DateOnly.FromDateTime(Ahora()), cancellationToken);

    public Task<IReadOnlyList<ProductoResumen>> ListarActivosAsync(CancellationToken cancellationToken = default) =>
        repositorio.ListarActivosAsync(cancellationToken);

    public Task<ProductoDetalle?> ObtenerAsync(Guid id, CancellationToken cancellationToken = default) =>
        repositorio.ObtenerDetalleAsync(id, cancellationToken);

    public Task<IReadOnlyList<OpcionDeLista>> ListarCategoriasAsync(CancellationToken cancellationToken = default) =>
        repositorio.ListarCategoriasActivasAsync(cancellationToken);

    public async Task<Resultado<OpcionDeLista>> CrearCategoriaAsync(
        string? nombre, CancellationToken cancellationToken = default)
    {
        var validacion = ElementoDeCatalogo.ValidarNombre(nombre);
        if (!validacion.EsExitoso)
        {
            return Resultado.Fallo<OpcionDeLista>(validacion.Error!);
        }

        string limpio = nombre!.Trim();

        var todas = await repositorio.ListarTodasLasCategoriasAsync(cancellationToken);
        var existente = todas.FirstOrDefault(c => TextoDeBusqueda.Normalizar(c.Nombre) == TextoDeBusqueda.Normalizar(limpio));
        if (existente is not null)
        {
            if (!existente.Activo)
            {
                existente.Activar();
                await repositorio.ActualizarCategoriaAsync(existente, cancellationToken);
            }

            return Resultado.Exito(new OpcionDeLista(existente.Id, existente.Nombre));
        }

        var nueva = new Categoria(limpio, todas.Count == 0 ? 1 : todas.Max(c => c.Orden) + 1);
        await repositorio.AgregarCategoriaAsync(nueva, cancellationToken);
        return Resultado.Exito(new OpcionDeLista(nueva.Id, nueva.Nombre));
    }

    public Task<Resultado<string>> PrepararImagenAsync(
        string rutaOrigen, CancellationToken cancellationToken = default) =>
        imagenes.GuardarAsync(rutaOrigen, cancellationToken);

    public void DescartarImagen(string imagenId) => imagenes.Eliminar(imagenId);

    public async Task<Resultado<Guid>> CrearAsync(
        ProductoEditado datos, int stockInicial, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(datos);
        var ahora = Ahora();

        var creacion = Producto.Crear(ADatosDeDominio(datos), ahora);
        if (!creacion.EsExitoso)
        {
            return Resultado.Fallo<Guid>(creacion.Error!);
        }

        var producto = creacion.Valor;
        var codigo = await ValidarCodigoAsync(producto.Codigo, null, cancellationToken);
        if (!codigo.EsExitoso)
        {
            return Resultado.Fallo<Guid>(codigo.Error!);
        }

        if (stockInicial < 0)
        {
            return Resultado.Fallo<Guid>("El stock inicial no puede ser negativo.");
        }

        MovimientoInventario? movimiento = null;
        if (stockInicial > 0)
        {
            movimiento = producto.RegistrarStockInicial(stockInicial, ahora).Valor;
        }

        if (!datos.Activo)
        {
            producto.Desactivar();
        }

        if (datos.ImagenNueva is not null)
        {
            producto.CambiarImagen(datos.ImagenNueva, ahora);
        }

        await GuardarOLimpiarImagenAsync(
            () => repositorio.AgregarAsync(producto, movimiento, cancellationToken), datos.ImagenNueva);
        return Resultado.Exito(producto.Id);
    }

    public async Task<Resultado> EditarAsync(Guid id, ProductoEditado datos, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(datos);
        var ahora = Ahora();

        var producto = await repositorio.ObtenerAsync(id, cancellationToken);
        if (producto is null)
        {
            return Resultado.Fallo(NoExiste);
        }

        var actualizacion = producto.Actualizar(ADatosDeDominio(datos), ahora);
        if (!actualizacion.EsExitoso)
        {
            return actualizacion;
        }

        var codigo = await ValidarCodigoAsync(producto.Codigo, id, cancellationToken);
        if (!codigo.EsExitoso)
        {
            return codigo;
        }

        if (datos.Activo)
        {
            producto.Activar();
        }
        else
        {
            producto.Desactivar();
        }

        string? imagenAnterior = producto.ImagenId;
        if (datos.ImagenNueva is not null || datos.QuitarImagen)
        {
            producto.CambiarImagen(datos.ImagenNueva, ahora);
        }

        await GuardarOLimpiarImagenAsync(
            () => repositorio.ActualizarAsync(producto, actualizacion.Valor, cancellationToken), datos.ImagenNueva);

        // La imagen vieja se borra solo cuando el cambio ya quedó guardado.
        if (imagenAnterior is not null && imagenAnterior != producto.ImagenId)
        {
            imagenes.Eliminar(imagenAnterior);
        }

        return Resultado.Exito();
    }

    public async Task<Resultado> EliminarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var producto = await repositorio.ObtenerAsync(id, cancellationToken);
        if (producto is null)
        {
            return Resultado.Fallo(NoExiste);
        }

        if (await repositorio.TieneHistorialAsync(id, cancellationToken))
        {
            return Resultado.Fallo(
                "Este producto ya tiene movimientos de inventario, así que no se puede eliminar. Puede desactivarlo.");
        }

        await repositorio.EliminarAsync(producto, cancellationToken);
        if (producto.ImagenId is not null)
        {
            imagenes.Eliminar(producto.ImagenId);
        }

        return Resultado.Exito();
    }

    private static DatosDeProducto ADatosDeDominio(ProductoEditado datos) =>
        new(datos.Codigo, datos.Nombre, datos.CategoriaId, Money.De(datos.Costo), Money.De(datos.PrecioVenta),
            datos.StockMinimo);

    private async Task<Resultado> ValidarCodigoAsync(string? codigo, Guid? exceptoId, CancellationToken cancellationToken) =>
        codigo is not null && await repositorio.ExisteCodigoAsync(codigo, exceptoId, cancellationToken)
            ? Resultado.Fallo($"Ya existe otro producto con el código {codigo}.")
            : Resultado.Exito();

    // Si la base falla, la imagen nueva se borra para no dejar archivos huérfanos.
    private async Task GuardarOLimpiarImagenAsync(Func<Task> guardar, string? imagenNueva)
    {
        try
        {
            await guardar();
        }
        catch
        {
            if (imagenNueva is not null)
            {
                imagenes.Eliminar(imagenNueva);
            }

            throw;
        }
    }

    private DateTime Ahora() => reloj.GetLocalNow().DateTime;
}
