using Treoven.Application.Productos;
using Treoven.Desktop.Productos;
using static Treoven.Desktop.Tests.Productos.BodegaDePrueba;

namespace Treoven.Desktop.Tests.Productos;

public sealed class ProductosViewModelTests
{
    private readonly BodegaDePrueba _bodega = new();

    private ProductosViewModel ViewModel => _bodega.ViewModel;

    [Fact]
    public async Task Avisos_CuentanLosActivosYNoCambianAlBuscar()
    {
        _bodega.Agregar(Producto("Bajo", stock: 2, minimo: 3));
        _bodega.Agregar(Producto("Agotado sin mínimo", stock: 0));
        _bodega.Agregar(Producto("Quieto", quieto: true));
        _bodega.Agregar(Producto("Gana poco", costo: 39_000m));
        _bodega.Agregar(Producto("Retirado", stock: 0, costo: 39_000m, activo: false));

        await ViewModel.CargarAsync();
        Cantidades().ShouldBe([4, 2, 1, 1]);

        ViewModel.Texto = "bajo";
        ViewModel.MostrarInactivos = true;
        Cantidades().ShouldBe([4, 2, 1, 1]);
    }

    [Theory]
    [InlineData(TipoDeAviso.PorReponer, "Agotado", "Bajo")]
    [InlineData(TipoDeAviso.SinVender, "Quieto")]
    [InlineData(TipoDeAviso.GananciaBaja, "Gana poco")]
    public async Task Aviso_DejaSoloLosSuyosYNuncaInactivos(TipoDeAviso tipo, params string[] esperados)
    {
        _bodega.Agregar(Producto("Agotado", stock: 0));
        _bodega.Agregar(Producto("Bajo", stock: 2, minimo: 3));
        _bodega.Agregar(Producto("Quieto", quieto: true));
        _bodega.Agregar(Producto("Gana poco", costo: 39_000m));
        _bodega.Agregar(Producto("Retirado", stock: 0, costo: 39_000m, activo: false));
        ViewModel.MostrarInactivos = true;
        await ViewModel.CargarAsync();

        Elegir(tipo);

        Nombres().ShouldBe(esperados);
        ViewModel.Avisos.Where(a => a.EsElegida).ShouldHaveSingleItem();
    }

    [Theory]
    [InlineData("libreta")]
    [InlineData("LIBRETA")]
    [InlineData("líbreta")]
    [InlineData("pasta")]
    public async Task Buscar_PorNombre_IgnoraTildesYMayusculas(string texto)
    {
        _bodega.Agregar(Producto("Libreta larga con pasta"));
        _bodega.Agregar(Producto("Termo nylon"));
        await ViewModel.CargarAsync();

        ViewModel.Texto = texto;

        Nombres().ShouldBe(["Libreta larga con pasta"]);
    }

    [Theory]
    [InlineData("ter-0", "Termo nylon")]
    [InlineData("%", "Bolso 50% cuero")]
    [InlineData("_", "Gorra a_b")]
    [InlineData("tenis", "Runner azul")]
    public async Task Buscar_PorCodigoPorCategoriaYConComodinesAlPieDeLaLetra(string texto, string esperado)
    {
        _bodega.Agregar(Producto("Bolso 50% cuero"));
        _bodega.Agregar(Producto("Gorra a_b"));
        _bodega.Agregar(Producto("Runner azul", "Ténis"));
        _bodega.Agregar(Producto("Termo nylon", codigo: "TER-01"));
        await ViewModel.CargarAsync();

        ViewModel.Texto = texto;

        Nombres().ShouldBe([esperado]);
    }

    [Fact]
    public async Task Grupos_PorCategoriaConUnidadesYValorAPrecioReal_YSinCategoriaAlFinal()
    {
        _bodega.Agregar(Producto("Amuleto", stock: 1, costo: 5_000m));
        _bodega.Agregar(Producto("Bota", "Zapatos", stock: 3, costo: 100_000m));
        _bodega.Agregar(Producto("Clásico", "Jeans", stock: 2, costo: 48_500m));
        _bodega.Agregar(Producto("Mom", "Jeans", stock: 4, costo: 50_000m));

        await ViewModel.CargarAsync();

        Nombres().ShouldBe(["Clásico", "Mom", "Bota", "Amuleto"]);
        Grupos().ShouldBe(
        [
            new GrupoDeBodega("Jeans", " · 2 productos", "6 unidades · ", "$ 297.000"),
            new GrupoDeBodega("Zapatos", " · 1 producto", "3 unidades · ", "$ 300.000"),
            new GrupoDeBodega("Sin categoría", " · 1 producto", "1 unidad · ", "$ 5.000"),
        ]);
        ViewModel.Resumen.ShouldBe("Inventario a precio real $ 602.000 · 10 unidades");
    }

    [Fact]
    public async Task Inactivos_SalenEnSuCategoriaSiSePidenYNoSuman()
    {
        _bodega.Agregar(Producto("Clásico", "Jeans", stock: 2, costo: 50_000m));
        _bodega.Agregar(Producto("Gorra", "Gorras", activo: false));
        _bodega.Agregar(Producto("Retirado", "Jeans", stock: 7, activo: false));
        await ViewModel.CargarAsync();
        Nombres().ShouldBe(["Clásico"]);

        ViewModel.MostrarInactivos = true;

        Nombres().ShouldBe(["Gorra", "Clásico", "Retirado"]);
        Grupos().ShouldBe(
        [
            new GrupoDeBodega("Gorras", " · solo inactivos", null, null),
            new GrupoDeBodega("Jeans", " · 1 producto", "2 unidades · ", "$ 100.000"),
        ]);
        ViewModel.Resumen.ShouldBe("Inventario a precio real $ 100.000 · 2 unidades · más 17 unidades de inactivos por $\u00a0340.000");
    }

    [Fact]
    public async Task MasVendidos_UnSoloGrupoPorUnidadesYEmpatePorNombre()
    {
        _bodega.Agregar(Producto("Bota", "Zapatos", vendidas: 5));
        _bodega.Agregar(Producto("Clásico", "Jeans", vendidas: 9));
        _bodega.Agregar(Producto("Mom", "Jeans", vendidas: 5));
        _bodega.Agregar(Producto("Sin salida", "Jeans"));
        await ViewModel.CargarAsync();

        VerMasVendidos();

        Nombres().ShouldBe(["Clásico", "Bota", "Mom"]);
        Grupos().ShouldHaveSingleItem().Titulo.ShouldBe("Más vendidos en 60 días");
    }

    [Theory]
    [InlineData("7701", 42, " · 42 vendidas", "Bota, código 7701, 42 vendidas, 10 unidades")]
    [InlineData("7701", 1, " · 1 vendida", "Bota, código 7701, 1 vendida, 10 unidades")]
    [InlineData(null, 1_250, "1.250 vendidas", "Bota, 1.250 vendidas, 10 unidades")]
    public async Task MasVendidos_CadaFilaDiceCuantasSeVendieron(string? codigo, int vendidas, string esperado, string lectura)
    {
        _bodega.Agregar(Producto("Bota", codigo: codigo, vendidas: vendidas));
        await ViewModel.CargarAsync();
        ViewModel.Filas.Single().Vendidas.ShouldBeNull();
        ViewModel.Filas.Single().Lectura.ShouldNotContain("vendida");

        VerMasVendidos();

        ViewModel.Filas.Single().Vendidas.ShouldBe(esperado);
        ViewModel.Filas.Single().Lectura.ShouldStartWith(lectura);
    }

    [Fact]
    public async Task MasVendidos_SinVentas_LoDice_YSiLoVacioEsPorLaBusquedaTambien()
    {
        _bodega.Agregar(Producto("Bota"));
        await ViewModel.CargarAsync();

        VerMasVendidos();
        ViewModel.SinResultados.ShouldBeTrue();
        ViewModel.MensajeSinResultados.ShouldBe("No hay ventas en los últimos 60 días.");

        ViewModel.Texto = "zzz";
        ViewModel.MensajeSinResultados.ShouldBe("No hay productos con estos filtros.");
        _bodega.Agregar(Producto("Gorra", vendidas: 2));
        await ViewModel.CargarAsync();
        ViewModel.Texto = "bota";
        ViewModel.MensajeSinResultados.ShouldBe("Ninguno de estos productos se vendió en los últimos 60 días.");
    }

    [Fact]
    public async Task MostrarInactivos_SoloSeOfreceConTodos_YConservaSuEstado()
    {
        _bodega.Agregar(Producto("Agotado", stock: 0));
        _bodega.Agregar(Producto("Retirado", activo: false));
        ViewModel.MostrarInactivos = true;
        await ViewModel.CargarAsync();
        var avisados = new List<string?>();
        ViewModel.PropertyChanged += (_, e) => avisados.Add(e.PropertyName);
        ViewModel.PuedeMostrarInactivos.ShouldBeTrue();

        Elegir(TipoDeAviso.PorReponer);
        ViewModel.PuedeMostrarInactivos.ShouldBeFalse();
        avisados.ShouldContain(nameof(ViewModel.PuedeMostrarInactivos));

        Elegir(TipoDeAviso.Todos);
        ViewModel.PuedeMostrarInactivos.ShouldBeTrue();
        ViewModel.MostrarInactivos.ShouldBeTrue();
        Nombres().ShouldBe(["Agotado", "Retirado"]);
    }

    [Fact]
    public async Task Recargar_ConservaElElegido_YLaFichaSigueAunqueYaNoEntreEnElAviso()
    {
        _bodega.Agregar(Producto("Agotado", stock: 0));
        var bajo = _bodega.Agregar(Producto("Bajo", stock: 1, minimo: 3));
        await ViewModel.CargarAsync();
        Elegir(TipoDeAviso.PorReponer);
        ViewModel.FilaSeleccionada = ViewModel.Filas[1];

        await ViewModel.CargarAsync();
        ViewModel.FilaSeleccionada.ShouldBe(ViewModel.Filas[1]);

        _bodega.Cambiar(bajo, ConStock(bajo, 20));
        await ViewModel.CargarAsync();

        Nombres().ShouldBe(["Agotado"]);
        ViewModel.FilaSeleccionada.ShouldBeNull();
        _bodega.Ficha.Producto!.Producto.StockActual.ShouldBe(20);

        Elegir(TipoDeAviso.Todos);
        ViewModel.FilaSeleccionada!.Producto.Id.ShouldBe(bajo.Producto.Id);
    }

    [Fact]
    public async Task Recargar_SiElProductoYaNoExiste_LaFichaQuedaVacia()
    {
        var unico = _bodega.Agregar(Producto("Bajo"));
        _bodega.Agregar(Producto("Otro"));
        await ViewModel.CargarAsync();
        ViewModel.FilaSeleccionada = ViewModel.Filas[0];

        _bodega.Productos.Bodega.Remove(unico);
        await ViewModel.CargarAsync();

        ViewModel.FilaSeleccionada.ShouldBeNull();
        _bodega.Ficha.HayProducto.ShouldBeFalse();
    }

    [Fact]
    public async Task DosCargasSeguidas_QuedaLaUltimaAunqueLaPrimeraTermineDespues()
    {
        _bodega.Agregar(Producto("Viejo"));
        var espera = _bodega.Productos.Espera = new TaskCompletionSource();
        var primera = ViewModel.CargarAsync();

        _bodega.Productos.Espera = null;
        _bodega.Productos.Bodega.Clear();
        _bodega.Agregar(Producto("Nuevo"));
        await ViewModel.CargarAsync();
        espera.SetResult();
        await primera;

        Nombres().ShouldBe(["Nuevo"]);
    }

    [Fact]
    public async Task CambioEnLaFicha_VuelveALeerLaBodega()
    {
        var bajo = _bodega.Agregar(Producto("Bajo", stock: 1, minimo: 3));
        _bodega.Editor.AlGuardar = () => _bodega.Cambiar(bajo, ConStock(bajo, 20));
        await ViewModel.CargarAsync();
        ViewModel.FilaSeleccionada = ViewModel.Filas[0];

        await _bodega.Ficha.EditarCommand.ExecuteAsync(null);

        ViewModel.FilaSeleccionada!.Producto.StockActual.ShouldBe(20);
        ViewModel.Avisos[1].Valor.Cantidad.ShouldBe(0);
    }

    [Fact]
    public async Task Nuevo_AlGuardarApareceEnLaLista()
    {
        await ViewModel.CargarAsync();
        ViewModel.SinProductos.ShouldBeTrue();
        _bodega.Editor.AlGuardar = () => _bodega.Agregar(Producto("Recién creado"));

        await ViewModel.NuevoCommand.ExecuteAsync(null);

        _bodega.Editor.Editados.ShouldBe([null]);
        Nombres().ShouldBe(["Recién creado"]);
        ViewModel.SinProductos.ShouldBeFalse();
    }

    [Fact]
    public async Task EstadosVacios_NoSeConfundenNiSalenAntesDeLeer()
    {
        (ViewModel.SinProductos, ViewModel.SinResultados).ShouldBe((false, false));

        _bodega.Agregar(Producto("Bota"));
        await ViewModel.CargarAsync();
        (ViewModel.SinProductos, ViewModel.SinResultados).ShouldBe((false, false));

        ViewModel.Texto = "zzz";
        (ViewModel.SinProductos, ViewModel.SinResultados).ShouldBe((false, true));
    }

    [Theory]
    [InlineData(0, "Vendido hoy")]
    [InlineData(1, "Ayer")]
    [InlineData(74, "Hace 74 días")]
    [InlineData(null, "Sin ventas")]
    public async Task Fila_DiceCuandoFueLaUltimaVenta(int? dias, string esperado)
    {
        _bodega.Agregar(Producto("Bota", diasSinVender: dias));

        await ViewModel.CargarAsync();

        ViewModel.Filas.Single().UltimaVenta.ShouldBe(esperado);
    }

    [Theory]
    [InlineData(0, null, 0d)]
    [InlineData(3, 2, 50d)]
    [InlineData(40, 2, 100d)]
    [InlineData(40, null, null)]
    public async Task Fila_LaBarraSeLlenaConElTripleDelMinimo(int stock, int? minimo, double? esperado)
    {
        _bodega.Agregar(Producto("Bota", stock: stock, minimo: minimo));

        await ViewModel.CargarAsync();

        ViewModel.Filas.Single().Existencias.ShouldBe(esperado);
    }

    [Fact]
    public async Task Fila_LaLecturaDiceTodoLoQueSeVe()
    {
        _bodega.Agregar(Producto("Bota", codigo: "B-1", stock: 1, minimo: 3, costo: 48_500m, precio: 89_000m, diasSinVender: 1));
        _bodega.Agregar(Producto("Regalo", costo: 0m, precio: 0m, activo: false));
        _bodega.Agregar(Producto("Sin precio", precio: 0m));
        ViewModel.MostrarInactivos = true;

        await ViewModel.CargarAsync();

        ViewModel.Filas.Select(f => f.Lectura).ShouldBe(
        [
            "Bota, código B-1, 1 unidad, por reponer, $ 89.000, ganancia 45 %, última venta: ayer",
            "Regalo, inactivo, 10 unidades, $ 0, última venta: sin ventas",
            "Sin precio, 10 unidades, $ 0, sin precio de venta, última venta: sin ventas",
        ]);
    }

    private static ProductoEnBodega ConStock(ProductoEnBodega producto, int stock) =>
        producto with { Producto = producto.Producto with { StockActual = stock } };

    private void Elegir(TipoDeAviso tipo) => ViewModel.Avisos.Single(a => a.Valor.Tipo == tipo).EsElegida = true;

    private void VerMasVendidos() => ViewModel.Ordenes.Single(o => o.Valor == OrdenDeBodega.MasVendidos).EsElegida = true;

    private IEnumerable<int> Cantidades() => ViewModel.Avisos.Select(a => a.Valor.Cantidad);

    private IEnumerable<string> Nombres() => ViewModel.Filas.Select(f => f.Producto.Nombre);

    private IEnumerable<GrupoDeBodega> Grupos() => ViewModel.Filas.Select(f => f.Grupo).Distinct();
}
