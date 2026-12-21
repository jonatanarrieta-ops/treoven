using Ledger.Application.Productos;
using Ledger.Domain.Common;
using Ledger.Domain.Configuracion;
using Ledger.Domain.Productos;
using Ledger.Infrastructure.Persistencia.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Tests.Persistencia;

public sealed class ProductoRepositoryTests : IAsyncLifetime
{
    private static readonly DateTime Fecha = new(2026, 12, 2, 10, 0, 0);

    private BaseDeDatosEnMemoria _baseDeDatos = null!;
    private ProductoRepository _repositorio = null!;
    private Guid _libretas;
    private Guid _termos;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        _repositorio = new ProductoRepository(_baseDeDatos.ComoFabrica());
        _libretas = await _baseDeDatos.CrearCategoriaAsync("Libretas");
        _termos = await _baseDeDatos.CrearCategoriaAsync("Termos");
        await _baseDeDatos.CrearCategoriaAsync("Sobres");
        await _baseDeDatos.CrearCategoriaAsync("Esferos");
        await _baseDeDatos.CrearCategoriaAsync("Vasos");
        await _baseDeDatos.CrearCategoriaAsync("Cuadernos");
    }

    public ValueTask DisposeAsync() => _baseDeDatos.DisposeAsync();

    [Theory]
    [InlineData("libreta")]
    [InlineData("LIBRETA")]
    [InlineData("líbreta")]
    [InlineData("pasta")]
    public async Task Buscar_PorNombre_IgnoraMayusculasYTildes(string texto)
    {
        await AgregarAsync("Libreta larga con pasta", "LIB-01", _libretas);
        await AgregarAsync("Termo acero", "TER-01", _termos);

        var encontrados = await _repositorio.BuscarAsync(new FiltroProductos(texto), Cancelacion);

        encontrados.Select(p => p.Nombre).ShouldBe(["Libreta larga con pasta"]);
    }

    [Fact]
    public async Task Buscar_PorCodigo_ParcialYSinMayusculas()
    {
        await AgregarAsync("Libreta larga con pasta", "LIB-01", _libretas);
        await AgregarAsync("Termo acero", "TER-01", _termos);

        var encontrados = await _repositorio.BuscarAsync(new FiltroProductos("ter-0"), Cancelacion);

        encontrados.Single().Codigo.ShouldBe("TER-01");
    }

    [Fact]
    public async Task Buscar_TextoConComodinesDeLike_SeBuscaLiteral()
    {
        await AgregarAsync("Libreta larga con pasta", "LIB-01", _libretas);

        (await _repositorio.BuscarAsync(new FiltroProductos("%"), Cancelacion)).ShouldBeEmpty();
        (await _repositorio.BuscarAsync(new FiltroProductos("_"), Cancelacion)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Buscar_TraeNombreDeCategoriaYValoresEnPesos()
    {
        await AgregarAsync("Libreta larga con pasta", "LIB-01", _libretas, stockInicial: 9);
        await AgregarAsync("Vaso de vidrio", null, null);

        var encontrados = await _repositorio.BuscarAsync(new FiltroProductos(), Cancelacion);

        var libreta = encontrados.Single(p => p.Codigo == "LIB-01");
        libreta.Categoria.ShouldBe("Libretas");
        libreta.Costo.ShouldBe(14_900m);
        libreta.PrecioVenta.ShouldBe(35_000m);
        libreta.StockActual.ShouldBe(9);
        encontrados.Single(p => p.Codigo is null).Categoria.ShouldBeNull();
    }

    [Fact]
    public async Task Buscar_FiltraPorCategoriaYOrdenaPorNombre()
    {
        await AgregarAsync("Termo sin tapa", null, _termos);
        await AgregarAsync("Libreta larga", null, _libretas);
        await AgregarAsync("Termo metálico rosa", null, _termos);

        var termos = await _repositorio.BuscarAsync(new FiltroProductos(CategoriaId: _termos), Cancelacion);

        termos.Select(p => p.Nombre).ShouldBe(["Termo metálico rosa", "Termo sin tapa"]);
    }

    [Fact]
    public async Task Buscar_OcultaInactivosSalvoQueSePidan()
    {
        var producto = await AgregarAsync("Sobre de manila", null, null);
        producto.Desactivar();
        await _repositorio.ActualizarAsync(producto, null, Cancelacion);

        (await _repositorio.BuscarAsync(new FiltroProductos(), Cancelacion)).ShouldBeEmpty();
        (await _repositorio.BuscarAsync(new FiltroProductos(IncluirInactivos: true), Cancelacion)).Count.ShouldBe(1);
    }

    [Fact]
    public async Task ExisteCodigo_SinMayusculasYExcluyendoElPropio()
    {
        var producto = await AgregarAsync("Libreta", "LIB-01", null);

        (await _repositorio.ExisteCodigoAsync("lib-01", null, Cancelacion)).ShouldBeTrue();
        (await _repositorio.ExisteCodigoAsync("LIB-01", producto.Id, Cancelacion)).ShouldBeFalse();
        (await _repositorio.ExisteCodigoAsync("LIB-02", null, Cancelacion)).ShouldBeFalse();
    }

    [Fact]
    public async Task Guardar_y_leer_conserva_la_presentacion_y_su_stock()
    {
        var producto = await AgregarAsync("Libreta", "LIB-01", null, stockInicial: 9);

        var leido = (await _repositorio.ObtenerAsync(producto.Id, Cancelacion))!;

        var presentacion = leido.Presentaciones.ShouldHaveSingleItem();
        presentacion.Id.ShouldBe(producto.PresentacionUnica.Id);
        presentacion.ProductoId.ShouldBe(producto.Id);
        presentacion.Codigo.ShouldBe("LIB-01");
        presentacion.StockActual.ShouldBe(9);
        presentacion.Costo.ShouldBe(Money.De(14_900m));
        leido.StockActual.ShouldBe(9);
    }

    [Fact]
    public async Task Codigo_repetido_con_otras_mayusculas_se_rechaza()
    {
        await AgregarAsync("Libreta", "ABC-1", null);

        var excepcion = await Should.ThrowAsync<DbUpdateException>(() => AgregarAsync("Otra libreta", "abc-1", null));
        excepcion.InnerException!.Message.ShouldContain("UNIQUE constraint failed: Presentacion.Codigo");
    }

    [Fact]
    public async Task La_base_impide_stock_negativo_en_la_presentacion()
    {
        var producto = await AgregarAsync("Libreta", null, null, stockInicial: 2);

        await using var contexto = _baseDeDatos.NuevoContexto();
        var excepcion = await Should.ThrowAsync<Microsoft.Data.Sqlite.SqliteException>(() => contexto.Database.ExecuteSqlAsync(
            $"UPDATE \"Presentacion\" SET \"StockActual\" = -1 WHERE \"Id\" = {producto.PresentacionUnica.Id}",
            Cancelacion));
        excepcion.Message.ShouldContain("CK_Presentacion_StockActual");
    }

    [Fact]
    public async Task VariosProductosSinCodigo_SePermiten()
    {
        await AgregarAsync("Vaso corto", null, null);
        await AgregarAsync("Vaso largo", null, null);

        (await _repositorio.BuscarAsync(new FiltroProductos(), Cancelacion)).Count.ShouldBe(2);
    }

    [Fact]
    public async Task Historial_ElStockInicialNoCuenta_UnAjusteSi()
    {
        var producto = await AgregarAsync("Libreta", null, null, stockInicial: 5);

        (await _repositorio.TieneHistorialAsync(producto.Id, Cancelacion)).ShouldBeFalse();
        (await _repositorio.ObtenerDetalleAsync(producto.Id, Cancelacion))!.PuedeEliminarse.ShouldBeTrue();

        await using (var contexto = _baseDeDatos.NuevoContexto())
        {
            await contexto.Database.ExecuteSqlAsync(
                $"""
                INSERT INTO MovimientoInventario (Id, PresentacionId, Tipo, Cantidad, CostoUnitarioCentavos, StockResultante,
                                                  CostoPromedioResultanteCentavos, Fecha)
                VALUES ({Guid.CreateVersion7()}, {producto.PresentacionUnica.Id}, 6, 1, 1490000, 6, 1490000,
                        '2026-12-03 10:00:00')
                """,
                Cancelacion);
        }

        (await _repositorio.TieneHistorialAsync(producto.Id, Cancelacion)).ShouldBeTrue();
        (await _repositorio.ObtenerDetalleAsync(producto.Id, Cancelacion))!.PuedeEliminarse.ShouldBeFalse();
    }

    [Fact]
    public async Task Eliminar_BorraElProductoYSuStockInicial()
    {
        var producto = await AgregarAsync("Libreta", null, null, stockInicial: 5);

        await _repositorio.EliminarAsync(producto, Cancelacion);

        await using var contexto = _baseDeDatos.NuevoContexto();
        (await contexto.Productos.CountAsync(Cancelacion)).ShouldBe(0);
        (await contexto.Presentaciones.CountAsync(Cancelacion)).ShouldBe(0);
        (await contexto.MovimientosInventario.CountAsync(Cancelacion)).ShouldBe(0);
    }

    [Fact]
    public async Task Actualizar_GuardaLosCambios()
    {
        var producto = await AgregarAsync("Libreta", "LIB-01", _libretas);
        producto.Actualizar(
            new DatosDeProducto("LIB-02", "Libreta corta", _termos, Money.De(15_000m), Money.De(30_000.5m), 2), Fecha);
        producto.CambiarImagen("0123456789abcdef0123456789abcdef", Fecha);

        await _repositorio.ActualizarAsync(producto, null, Cancelacion);

        var detalle = (await _repositorio.ObtenerDetalleAsync(producto.Id, Cancelacion))!;
        detalle.Codigo.ShouldBe("LIB-02");
        detalle.Costo.ShouldBe(15_000m);
        detalle.Nombre.ShouldBe("Libreta corta");
        detalle.CategoriaId.ShouldBe(_termos);
        detalle.PrecioVenta.ShouldBe(30_000.5m);
        detalle.StockMinimo.ShouldBe(2);
        detalle.ImagenId.ShouldBe("0123456789abcdef0123456789abcdef");
    }

    [Fact]
    public async Task ListarCategoriasActivas_OmiteLasDesactivadas()
    {
        await using (var contexto = _baseDeDatos.NuevoContexto())
        {
            var vasos = await contexto.Categorias.SingleAsync(c => c.Nombre == "Vasos", Cancelacion);
            vasos.Desactivar();
            await contexto.SaveChangesAsync(Cancelacion);
        }

        var categorias = await _repositorio.ListarCategoriasActivasAsync(Cancelacion);

        categorias.Select(c => c.Nombre).ShouldBe(["Libretas", "Termos", "Sobres", "Esferos", "Cuadernos"]);
    }

    [Fact]
    public async Task AgregarYActualizarCategoria_LaGuardanYLaCambian()
    {
        var marcadores = new Categoria("Marcadores", 7);

        await _repositorio.AgregarCategoriaAsync(marcadores, Cancelacion);
        marcadores.Desactivar();
        await _repositorio.ActualizarCategoriaAsync(marcadores, Cancelacion);

        var guardada = (await _repositorio.ListarTodasLasCategoriasAsync(Cancelacion)).Single(c => c.Id == marcadores.Id);
        guardada.Nombre.ShouldBe("Marcadores");
        guardada.Activo.ShouldBeFalse();
    }

    private async Task<Producto> AgregarAsync(string nombre, string? codigo, Guid? categoriaId, int stockInicial = 0)
    {
        var producto = Producto.Crear(
            new DatosDeProducto(codigo, nombre, categoriaId, Money.De(14_900m), Money.De(35_000m), null), Fecha).Valor;
        var movimiento = stockInicial > 0 ? producto.RegistrarStockInicial(stockInicial, Fecha).Valor : null;
        await _repositorio.AgregarAsync(producto, movimiento, Cancelacion);
        return producto;
    }
}
