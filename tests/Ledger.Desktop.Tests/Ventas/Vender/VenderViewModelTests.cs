using System.Globalization;
using Ledger.Application.Productos;
using Ledger.Application.Ventas;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Ventas.Vender;

namespace Ledger.Desktop.Tests.Ventas.Vender;

public sealed class VenderViewModelTests
{
    private readonly VentasFalsas _ventas = new();
    private readonly ProductosFalsos _productos = new();
    private readonly VenderViewModel _vm;

    public VenderViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _vm = new VenderViewModel(
            _ventas, _productos, new ImagenesFalsas(), new VentanasDeCajaFalsas(),
            new RecibosFalsos().ViewModel(), new RegistroFalso<VenderViewModel>());
    }

    private async Task<LineaEnVenta> ConUnaLineaAsync(int indice = 0)
    {
        await _vm.CargarAsync();
        _vm.AgregarCommand.Execute(_vm.Productos[indice]);
        return _vm.Carrito.Lineas.Single();
    }

    [Fact]
    public async Task Cargar_TraeProductosYCategoriasConTodoElegido()
    {
        await _vm.CargarAsync();

        _vm.Productos.Select(p => p.Producto.Nombre).ShouldBe(["Libreta larga", "Termo nylon"]);
        _vm.Productos.Select(p => p.RutaImagen).ShouldBe([null, "detalle/abc.jpg"]);
        _vm.Categorias.Select(c => c.Nombre).ShouldBe(["Todo", "Libretas", "Termos"]);
        _vm.Categorias.Single(c => c.EsElegida).Nombre.ShouldBe("Todo");
    }

    [Fact]
    public async Task AdvertenciaAlCerrar_SoloConUnaVentaSinCobrar()
    {
        _vm.AdvertenciaAlCerrar.ShouldBeNull();

        await ConUnaLineaAsync();
        _vm.AdvertenciaAlCerrar.ShouldBe("Hay una venta sin cobrar en Vender. Si cierra ahora, se pierde.");

        await _vm.CobrarCommand.ExecuteAsync(null);
        _vm.AdvertenciaAlCerrar.ShouldBeNull();
    }

    [Fact]
    public async Task Buscar_IgnoraTildesYMayusculasYFiltraPorCodigo()
    {
        await _vm.CargarAsync();

        _vm.Texto = "LÍBRETA";
        _vm.Productos.Single().Producto.Nombre.ShouldBe("Libreta larga");

        _vm.Texto = "lib-01";
        _vm.Productos.Single().Producto.Nombre.ShouldBe("Libreta larga");

        _vm.Texto = "nada";
        _vm.SinProductos.ShouldBeTrue();
    }

    // Quien abre el programa por primera vez no ha buscado nada: hay que decirle qué sigue.
    [Fact]
    public async Task SinNadaQueMostrar_ElMensajeDicePorQue()
    {
        _vm.SinProductos.ShouldBeFalse();
        _productos.Categorias.Add(new OpcionDeLista(Guid.CreateVersion7(), "Agendas"));
        await _vm.CargarAsync();

        _vm.Texto = "nada";
        _vm.MensajeSinProductos.ShouldBe("Ningún producto disponible con esa búsqueda.");

        _vm.Texto = string.Empty;
        _vm.Categorias[3].EsElegida = true;
        _vm.SinProductos.ShouldBeTrue();
        _vm.MensajeSinProductos.ShouldBe("No hay productos en esta categoría.");

        _productos.Todos.Clear();
        await _vm.CargarAsync();
        _vm.SinProductos.ShouldBeTrue();
        _vm.MensajeSinProductos.ShouldBe("Todavía no hay productos para vender. Agréguelos en Productos.");
    }

    [Fact]
    public async Task ElegirCategoria_FiltraYSueltaLaAnterior()
    {
        await _vm.CargarAsync();

        _vm.Categorias[2].EsElegida = true;

        _vm.Productos.Single().Producto.Nombre.ShouldBe("Termo nylon");
        _vm.Categorias.Count(c => c.EsElegida).ShouldBe(1);
    }

    [Fact]
    public async Task VolverACargar_ConservaLaCategoriaYTraeLasNuevas()
    {
        await _vm.CargarAsync();
        _vm.Categorias[2].EsElegida = true;
        _productos.Categorias.Insert(0, new OpcionDeLista(Guid.CreateVersion7(), "Agendas"));

        await _vm.CargarAsync();

        _vm.Categorias.Select(c => c.Nombre).ShouldBe(["Todo", "Agendas", "Libretas", "Termos"]);
        _vm.Categorias.Single(c => c.EsElegida).Nombre.ShouldBe("Termos");
        _vm.Productos.Single().Producto.Nombre.ShouldBe("Termo nylon");
    }

    [Fact]
    public async Task TocarLaMismaFicha_DosVeces_SumaDosUnidades()
    {
        var linea = await ConUnaLineaAsync();

        _vm.AgregarCommand.Execute(_vm.Productos[0]);

        linea.Cantidad.ShouldBe(2);
        _vm.Cobro.Total.ShouldBe("$ 96.000");
    }

    [Fact]
    public async Task Agregar_SinStock_AvisaYElSiguienteCambioQuitaElAviso()
    {
        _productos.CambiarStock(ProductosFalsos.Libreta, 1);
        var linea = await ConUnaLineaAsync();

        _vm.AgregarCommand.Execute(_vm.Productos[0]);

        _vm.Aviso.Mensaje.ShouldStartWith("No hay suficiente stock de \"Libreta larga\"");
        _vm.Aviso.EstaVisible.ShouldBeTrue();

        linea.TextoPrecio = "45.000";
        _vm.Aviso.EstaVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task EnterEnElBuscador_ConUnSoloResultado_LoAgregaYLimpiaElBuscador()
    {
        await _vm.CargarAsync();
        _vm.Texto = "termo";

        _vm.AgregarBuscadoCommand.Execute(null);

        _vm.Carrito.Lineas.Single().Producto.Producto.Id.ShouldBe(ProductosFalsos.Termo);
        _vm.Texto.ShouldBeEmpty();
        _vm.Productos.Count.ShouldBe(2);
    }

    [Theory]
    [InlineData("l")]
    [InlineData("")]
    [InlineData("nada")]
    public async Task EnterEnElBuscador_ConVarios_NoAgrega(string texto)
    {
        await _vm.CargarAsync();
        _vm.Texto = texto;

        _vm.AgregarBuscadoCommand.Execute(null);

        _vm.Carrito.Lineas.ShouldBeEmpty();
        _vm.Texto.ShouldBe(texto);
    }

    // Un lector de barras escribe el código y Enter: que otro código empiece igual no puede estorbar.
    [Fact]
    public async Task EnterEnElBuscador_ConUnCodigoExacto_LoAgregaAunqueOtroLoContenga()
    {
        _productos.Todos.Add(_productos.Todos[0] with { Id = Guid.CreateVersion7(), Codigo = "LIB-012", Nombre = "Libreta corta" });
        await _vm.CargarAsync();
        _vm.Categorias[2].EsElegida = true;
        _vm.Texto = "lib-01";

        _vm.AgregarBuscadoCommand.Execute(null);

        _vm.Carrito.Lineas.Single().Producto.Producto.Id.ShouldBe(ProductosFalsos.Libreta);
    }

    [Fact]
    public async Task VolverACargar_ConservaLaVentaAMedias()
    {
        var linea = await ConUnaLineaAsync();
        linea.TextoPrecio = "45.000";
        _vm.Cobro.Cliente = "Pedro";
        _vm.Cobro.EsCredito = true;
        _vm.Cobro.Abono = "5.000";
        _vm.Texto = "termo";
        _vm.Aviso.MostrarError("Uno viejo");
        _productos.CambiarStock(ProductosFalsos.Libreta, 0);

        await _vm.CargarAsync();

        _vm.Carrito.Lineas.Single().ShouldBeSameAs(linea);
        linea.TextoPrecio.ShouldBe("45.000");
        linea.Error.ShouldBe("Se agotó.");
        _vm.Cobro.Cliente.ShouldBe("Pedro");
        _vm.Cobro.EsCredito.ShouldBeTrue();
        _vm.Cobro.Saldo.ShouldBe("$ 40.000");
        _vm.Texto.ShouldBeEmpty();
        _vm.Aviso.EstaVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task Vaciar_EmpiezaOtraVentaDesdeCero()
    {
        await ConUnaLineaAsync();
        _vm.Cobro.Cliente = "Laura";
        _vm.Cobro.EsCredito = true;

        _vm.VaciarCommand.Execute(null);

        _vm.SinLineas.ShouldBeTrue();
        _vm.Cobro.Cliente.ShouldBeEmpty();
        _vm.Cobro.Contacto.ShouldBeEmpty();
        _vm.Cobro.EsCredito.ShouldBeFalse();
    }

    [Fact]
    public async Task Cobrar_EnviaLoQueSeVe()
    {
        var linea = await ConUnaLineaAsync(1);
        linea.TextoCantidad = "2";
        linea.TextoPrecio = "15.000";
        _vm.Cobro.Cliente = "Laura";
        _vm.Cobro.EsCredito = true;
        _vm.Cobro.Abono = "10.000";
        _vm.Cobro.AplicarComision = true;
        _vm.Cobro.Comision = "7,5";

        await _vm.CobrarCommand.ExecuteAsync(null);

        var datos = _ventas.Registrada!;
        datos.Cliente.ShouldBe("Laura");
        datos.Contacto.ShouldBe("3001234567");
        datos.CanalVentaId.ShouldBe(VentasFalsas.Tienda.Id);
        datos.EsCredito.ShouldBeTrue();
        datos.AbonoInicial.ShouldBe(10_000m);
        datos.PorcentajeComision.ShouldBe(7.5m);
        datos.MetodoPagoId.ShouldBe(VentasFalsas.Efectivo);
        datos.Lineas.Single().ShouldBe(new LineaVentaNueva(ProductosFalsos.Termo, 2, 15_000m));
    }

    [Fact]
    public async Task Cobrar_ConExito_LimpiaTodoYRefrescaElStock()
    {
        await ConUnaLineaAsync();
        _ventas.AlRegistrar = _ => _productos.CambiarStock(ProductosFalsos.Libreta, 2);
        _vm.Cobro.Cliente = "Laura";
        _vm.Cobro.EsCredito = true;
        _vm.Cobro.Abono = "1.000";
        _vm.Cobro.FechaAcordada = new DateTime(2027, 1, 15);
        _vm.Cobro.AplicarComision = true;
        _vm.Cobro.Comision = "10";
        _vm.Cobro.CanalSeleccionado = VentasFalsas.WhatsApp;
        _vm.Cobro.MetodoSeleccionado = _vm.Cobro.MetodosPago[1];
        _vm.Texto = "libreta";
        int avisos = 0;
        _vm.VentaRegistrada += (_, _) => avisos++;

        await _vm.CobrarCommand.ExecuteAsync(null);

        _vm.Cobrada!.Titulo.ShouldBe("Venta N° 7 cobrada");
        _vm.Aviso.EstaVisible.ShouldBeFalse();
        _vm.SinLineas.ShouldBeTrue();
        _vm.Texto.ShouldBeEmpty();
        _vm.Cobro.Total.ShouldBe("$ 0");
        _vm.Cobro.Cliente.ShouldBeEmpty();
        _vm.Cobro.Contacto.ShouldBeEmpty();
        _vm.Cobro.EsCredito.ShouldBeFalse();
        _vm.Cobro.Abono.ShouldBe("0");
        _vm.Cobro.FechaAcordada.ShouldBeNull();
        _vm.Cobro.AplicarComision.ShouldBeFalse();
        _vm.Cobro.Comision.ShouldBeEmpty();
        _vm.Cobro.CanalSeleccionado.ShouldBe(VentasFalsas.Tienda);
        _vm.Cobro.MetodoSeleccionado!.Id.ShouldBe(VentasFalsas.Efectivo);
        _vm.Productos[0].Producto.StockActual.ShouldBe(2);
        avisos.ShouldBe(1);
    }

    [Fact]
    public async Task Cobrar_ConTextoInvalido_NoLlamaAlServicio()
    {
        var linea = await ConUnaLineaAsync();
        linea.TextoPrecio = "abc";

        await _vm.CobrarCommand.ExecuteAsync(null);

        _ventas.Llamadas.ShouldBe(0);
        _vm.Aviso.Mensaje.ShouldStartWith("\"Libreta larga\": escriba el precio");
        _vm.Carrito.Lineas.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Cobrar_ErrorDelServicio_SeMuestraYNoLimpia()
    {
        await ConUnaLineaAsync();
        _vm.Cobro.EsCredito = true;
        _ventas.Error = "Una venta a crédito necesita el cliente: escriba su nombre.";

        await _vm.CobrarCommand.ExecuteAsync(null);

        _vm.Aviso.Mensaje.ShouldBe(_ventas.Error);
        _vm.Carrito.Lineas.Count.ShouldBe(1);
        _vm.Cobro.EsCredito.ShouldBeTrue();
    }
}
