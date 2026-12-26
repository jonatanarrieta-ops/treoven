using Ivranoq.Application.Productos;
using Ivranoq.Desktop.Tests.Dobles;
using Ivranoq.Desktop.Ventas.Vender;

namespace Ivranoq.Desktop.Tests.Ventas.Vender;

public sealed class VitrinaSinCambiosTests
{
    private readonly ProductosFalsos _productos = new();
    private readonly VenderViewModel _vm;

    public VitrinaSinCambiosTests() => _vm = new VenderViewModel(
        new VentasFalsas(), _productos, new ImagenesFalsas(), new VentanasDeCajaFalsas(),
        new RecibosFalsos().ViewModel(), new RegistroFalso<VenderViewModel>());

    // Cambiar la lista dibujaría otra vez todas las fichas. Los productos leídos son otros objetos con los mismos datos.
    [Fact]
    public async Task VolverSinCambios_ConservaLaMismaLista()
    {
        await _vm.CargarAsync();
        var antes = _vm.Productos;
        Cambiar(p => p with { });

        await _vm.CargarAsync();

        _vm.Productos.ShouldBeSameAs(antes);
        antes.Count.ShouldBeGreaterThan(1);
    }

    public static TheoryData<string, Func<ProductoResumen, ProductoResumen>> Cambios => new()
    {
        { "precio", p => p with { PrecioVenta = p.PrecioVenta + 1 } },
        { "existencias", p => p with { StockActual = p.StockActual + 1 } },
        { "nombre", p => p with { Nombre = p.Nombre + " nueva" } },
        { "foto", p => p with { ImagenId = "otra.jpg" } },
    };

    [Theory]
    [MemberData(nameof(Cambios), DisableDiscoveryEnumeration = true)]
    public async Task SiCambiaUnProducto_LaListaCambia(string que, Func<ProductoResumen, ProductoResumen> cambio)
    {
        await _vm.CargarAsync();
        Cambiar(cambio);

        await _vm.CargarAsync();

        _vm.Productos.Select(p => p.Producto).ShouldBe(_productos.Todos, que);
    }

    [Fact]
    public async Task SiCambiaElOrden_LaListaCambia()
    {
        await _vm.CargarAsync();
        _productos.Todos.Reverse();

        await _vm.CargarAsync();

        _vm.Productos.Select(p => p.Producto).ShouldBe(_productos.Todos);
    }

    [Fact]
    public async Task ConLaListaVaciaAntesYDespues_AvisaQueYaSeLeyo()
    {
        _productos.Todos.Clear();
        var avisados = Avisados();
        _vm.SinProductos.ShouldBeFalse();

        await _vm.CargarAsync();

        _vm.SinProductos.ShouldBeTrue();
        avisados.ShouldContain(nameof(VenderViewModel.SinProductos));
        avisados.ShouldContain(nameof(VenderViewModel.MensajeSinProductos));
    }

    [Fact]
    public async Task SinResultadosYYaSinProductos_AvisaElMensajeNuevo()
    {
        await _vm.CargarAsync();
        _vm.Texto = "nada";
        _vm.SinProductos.ShouldBeTrue();
        _productos.Todos.Clear();
        var avisados = Avisados();

        await _vm.CargarAsync();

        avisados.ShouldContain(nameof(VenderViewModel.MensajeSinProductos));
        _vm.MensajeSinProductos.ShouldBe("Todavía no hay productos para vender. Agréguelos en Productos.");
    }

    private List<string?> Avisados()
    {
        var avisados = new List<string?>();
        _vm.PropertyChanged += (_, e) => avisados.Add(e.PropertyName);
        return avisados;
    }

    private void Cambiar(Func<ProductoResumen, ProductoResumen> cambio)
    {
        var nuevos = _productos.Todos.Select(cambio).ToList();
        _productos.Todos.Clear();
        _productos.Todos.AddRange(nuevos);
    }
}
