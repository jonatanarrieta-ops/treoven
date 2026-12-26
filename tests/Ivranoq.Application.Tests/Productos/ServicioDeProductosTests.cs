using Ivranoq.Application.Productos;
using Ivranoq.Application.Tests.Dobles;
using Ivranoq.Domain.Common;
using Ivranoq.Domain.Configuracion;
using Ivranoq.Domain.Inventario;

namespace Ivranoq.Application.Tests.Productos;

public sealed class ServicioDeProductosTests
{
    private static readonly Guid Libretas = Guid.CreateVersion7();

    private readonly ProductosEnMemoria _repositorio = new();
    private readonly BodegaFalsa _bodega = new();
    private readonly AlmacenDeImagenesFalso _imagenes = new();
    private readonly ServicioDeProductos _servicio;

    public ServicioDeProductosTests() =>
        _servicio = new ServicioDeProductos(_repositorio, _bodega, _imagenes, TimeProvider.System);

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    private static ProductoEditado Libreta(
        string? codigo = "LIB-01", string? imagen = null, bool quitarImagen = false, bool activo = true) =>
        new(codigo, "Libreta larga con pasta", Libretas, 14_900m, 35_000m, 2, activo, imagen, quitarImagen);

    [Fact]
    public async Task Crear_ConStockInicial_GuardaProductoYMovimiento()
    {
        var resultado = await _servicio.CrearAsync(Libreta(), stockInicial: 9, Cancelacion);

        resultado.Valor.ShouldBe(_repositorio.Unico.Id);
        _repositorio.Unico.StockActual.ShouldBe(9);
        _repositorio.Movimientos.Single().Tipo.ShouldBe(TipoMovimiento.StockInicial);
    }

    [Fact]
    public async Task Crear_SinStockInicial_NoCreaMovimiento()
    {
        (await _servicio.CrearAsync(Libreta(), stockInicial: 0, Cancelacion)).EsExitoso.ShouldBeTrue();

        _repositorio.Movimientos.ShouldBeEmpty();
    }

    [Fact]
    public async Task Crear_StockInicialNegativo_Falla()
    {
        var resultado = await _servicio.CrearAsync(Libreta(), stockInicial: -1, Cancelacion);

        resultado.Error.ShouldBe("El stock inicial no puede ser negativo.");
    }

    [Fact]
    public async Task Crear_CodigoRepetido_FallaSinImportarMayusculas()
    {
        await _servicio.CrearAsync(Libreta(codigo: "LIB-01"), 0, Cancelacion);

        var resultado = await _servicio.CrearAsync(Libreta(codigo: "lib-01"), 0, Cancelacion);

        resultado.Error.ShouldBe("Ya existe otro producto con el código lib-01.");
    }

    [Fact]
    public async Task Crear_VariosSinCodigo_SePermite()
    {
        (await _servicio.CrearAsync(Libreta(codigo: null), 0, Cancelacion)).EsExitoso.ShouldBeTrue();
        (await _servicio.CrearAsync(Libreta(codigo: " "), 0, Cancelacion)).EsExitoso.ShouldBeTrue();
    }

    [Fact]
    public async Task PrepararImagen_DevuelveElIdentificador()
    {
        (await _servicio.PrepararImagenAsync("foto.jpg", Cancelacion)).Valor.ShouldBe("img1");
    }

    [Fact]
    public async Task PrepararImagen_ArchivoQueNoEsImagen_Falla()
    {
        var resultado = await _servicio.PrepararImagenAsync("notas.txt", Cancelacion);

        resultado.Error.ShouldBe("El archivo no es una imagen válida.");
    }

    [Fact]
    public void DescartarImagen_LaBorra()
    {
        _servicio.DescartarImagen("img7");

        _imagenes.Eliminadas.ShouldBe(["img7"]);
    }

    [Fact]
    public async Task Crear_ConImagen_LaAsigna()
    {
        await _servicio.CrearAsync(Libreta(imagen: "img1"), 0, Cancelacion);

        _repositorio.Unico.ImagenId.ShouldBe("img1");
    }

    [Fact]
    public async Task Crear_SiLaBaseFalla_ElSegundoIntentoConservaLaImagen()
    {
        _repositorio.FallarAlGuardar = true;

        await Should.ThrowAsync<InvalidOperationException>(
            () => _servicio.CrearAsync(Libreta(imagen: "img1"), 0, Cancelacion));
        _repositorio.FallarAlGuardar = false;
        await _servicio.CrearAsync(Libreta(imagen: "img1"), 0, Cancelacion);

        _repositorio.Unico.ImagenId.ShouldBe("img1");
        _imagenes.Eliminadas.ShouldBeEmpty();
    }

    [Fact]
    public async Task Crear_Inactivo_QuedaInactivo()
    {
        await _servicio.CrearAsync(Libreta(activo: false), 0, Cancelacion);

        _repositorio.Unico.Activo.ShouldBeFalse();
    }

    [Fact]
    public async Task Editar_CambiaDatosSinTocarElStock()
    {
        var id = (await _servicio.CrearAsync(Libreta(), 9, Cancelacion)).Valor;

        var editado = new ProductoEditado("LIB-02", "Libreta corta", null, 15_000m, 32_000m, null, Activo: false);
        (await _servicio.EditarAsync(id, editado, Cancelacion)).EsExitoso.ShouldBeTrue();

        var producto = _repositorio.Unico;
        producto.Nombre.ShouldBe("Libreta corta");
        producto.Codigo.ShouldBe("LIB-02");
        producto.CategoriaId.ShouldBeNull();
        producto.StockActual.ShouldBe(9);
        producto.Activo.ShouldBeFalse();
    }

    [Fact]
    public async Task Editar_ElPrecioRealConStock_GuardaElCambioEnElKardex()
    {
        var id = (await _servicio.CrearAsync(Libreta(), 9, Cancelacion)).Valor;

        var editado = new ProductoEditado("LIB-01", "Libreta larga con pasta", Libretas, 16_000m, 35_000m, 2, Activo: true);
        (await _servicio.EditarAsync(id, editado, Cancelacion)).EsExitoso.ShouldBeTrue();

        _repositorio.Movimientos.Select(m => m.Tipo).ShouldBe([TipoMovimiento.StockInicial, TipoMovimiento.AjusteDeCosto]);
        _repositorio.Movimientos[^1].CostoUnitario.ShouldBe(Money.De(16_000m));
    }

    [Fact]
    public async Task Editar_ConElMismoCodigo_NoChocaConsigoMismo()
    {
        var id = (await _servicio.CrearAsync(Libreta(codigo: "LIB-01"), 0, Cancelacion)).Valor;

        (await _servicio.EditarAsync(id, Libreta(codigo: "LIB-01"), Cancelacion)).EsExitoso.ShouldBeTrue();
    }

    [Fact]
    public async Task Editar_ConImagenNueva_BorraLaAnteriorDespuesDeGuardar()
    {
        var id = (await _servicio.CrearAsync(Libreta(imagen: "img1"), 0, Cancelacion)).Valor;

        await _servicio.EditarAsync(id, Libreta(imagen: "img2"), Cancelacion);

        _repositorio.Unico.ImagenId.ShouldBe("img2");
        _imagenes.Eliminadas.ShouldBe(["img1"]);
    }

    [Fact]
    public async Task Editar_QuitarImagen_LaBorra()
    {
        var id = (await _servicio.CrearAsync(Libreta(imagen: "img1"), 0, Cancelacion)).Valor;

        await _servicio.EditarAsync(id, Libreta(quitarImagen: true), Cancelacion);

        _repositorio.Unico.ImagenId.ShouldBeNull();
        _imagenes.Eliminadas.ShouldBe(["img1"]);
    }

    [Fact]
    public async Task Editar_SinTocarLaImagen_LaConserva()
    {
        var id = (await _servicio.CrearAsync(Libreta(imagen: "img1"), 0, Cancelacion)).Valor;

        await _servicio.EditarAsync(id, Libreta(), Cancelacion);

        _repositorio.Unico.ImagenId.ShouldBe("img1");
        _imagenes.Eliminadas.ShouldBeEmpty();
    }

    [Fact]
    public async Task Editar_SiLaBaseFalla_NoBorraNingunaYElSegundoIntentoConservaLaNueva()
    {
        var id = (await _servicio.CrearAsync(Libreta(imagen: "img1"), 0, Cancelacion)).Valor;
        _repositorio.FallarAlGuardar = true;

        await Should.ThrowAsync<InvalidOperationException>(
            () => _servicio.EditarAsync(id, Libreta(imagen: "img2"), Cancelacion));
        _imagenes.Eliminadas.ShouldBeEmpty();

        _repositorio.FallarAlGuardar = false;
        (await _servicio.EditarAsync(id, Libreta(imagen: "img2"), Cancelacion)).EsExitoso.ShouldBeTrue();

        _repositorio.Unico.ImagenId.ShouldBe("img2");
        _imagenes.Eliminadas.ShouldNotContain("img2");
    }

    [Fact]
    public async Task Editar_ProductoInexistente_Falla()
    {
        (await _servicio.EditarAsync(Guid.CreateVersion7(), Libreta(), Cancelacion)).Error.ShouldBe("El producto no existe.");
    }

    [Fact]
    public async Task ListarBodega_PreguntaConLaFechaDeHoy()
    {
        var reloj = new RelojFijo(new DateTimeOffset(2026, 12, 22, 23, 30, 0, TimeSpan.FromHours(-5)));
        var servicio = new ServicioDeProductos(_repositorio, _bodega, _imagenes, reloj);

        await servicio.ListarBodegaAsync(Cancelacion);

        _bodega.Hoy.ShouldBe(new DateOnly(2026, 12, 22));
    }

    [Fact]
    public async Task Eliminar_SinHistorial_LoBorraConSuImagen()
    {
        var id = (await _servicio.CrearAsync(Libreta(imagen: "img1"), 5, Cancelacion)).Valor;

        (await _servicio.EliminarAsync(id, Cancelacion)).EsExitoso.ShouldBeTrue();

        (await _servicio.ListarActivosAsync(Cancelacion)).ShouldBeEmpty();
        _imagenes.Eliminadas.ShouldBe(["img1"]);
    }

    [Fact]
    public async Task Eliminar_ConHistorial_FallaYSugiereDesactivar()
    {
        var id = (await _servicio.CrearAsync(Libreta(), 5, Cancelacion)).Valor;
        _repositorio.ConHistorial.Add(id);

        var resultado = await _servicio.EliminarAsync(id, Cancelacion);

        resultado.Error!.ShouldContain("Puede desactivarlo");
        (await _servicio.ListarActivosAsync(Cancelacion)).Count.ShouldBe(1);
    }

    [Fact]
    public async Task CrearCategoria_LaAgregaAlFinal()
    {
        _repositorio.Categorias.Add(new Categoria("Libretas", 1));

        var creada = await _servicio.CrearCategoriaAsync("  Marcadores ", Cancelacion);

        creada.Valor.ShouldBe(new OpcionDeLista(_repositorio.Categorias[1].Id, "Marcadores"));
        _repositorio.Categorias[1].Orden.ShouldBe(2);
    }

    [Fact]
    public async Task CrearCategoria_QueYaExiste_LaReutilizaYLaReactiva()
    {
        var libretas = new Categoria("Libretas", 1);
        libretas.Desactivar();
        _repositorio.Categorias.Add(libretas);

        var creada = await _servicio.CrearCategoriaAsync("LIBRETAS", Cancelacion);

        creada.Valor.Nombre.ShouldBe("Libretas");
        libretas.Activo.ShouldBeTrue();
        _repositorio.Categorias.Count.ShouldBe(1);
    }

    [Theory]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task CrearCategoria_SinNombre_Falla(string? nombre) =>
        (await _servicio.CrearCategoriaAsync(nombre, Cancelacion)).EsExitoso.ShouldBeFalse();

    private sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone { get; } =
            TimeZoneInfo.CreateCustomTimeZone("Tienda", ahora.Offset, "Tienda", "Tienda");

        public override DateTimeOffset GetUtcNow() => ahora.ToUniversalTime();
    }
}
