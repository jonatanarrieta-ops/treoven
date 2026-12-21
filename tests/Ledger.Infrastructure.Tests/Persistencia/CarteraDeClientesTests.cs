using Ledger.Application.Ventas;
using Ledger.Domain.Common;
using Ledger.Domain.Productos;
using Ledger.Domain.Ventas;
using Ledger.Infrastructure.Persistencia.Configuraciones;
using Ledger.Infrastructure.Persistencia.Repositorios;

namespace Ledger.Infrastructure.Tests.Persistencia;

public sealed class CarteraDeClientesTests : IAsyncLifetime
{
    private static readonly DateTime Ahora = new(2026, 12, 3, 10, 0, 0);

    private BaseDeDatosEnMemoria _baseDeDatos = null!;
    private VentaRepository _ventas = null!;
    private ServicioDeClientes _clientes = null!;
    private ConsultaDeVentas _consultaDeVentas = null!;
    private Guid _libreta;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        var fabrica = _baseDeDatos.ComoFabrica();
        _ventas = new VentaRepository(fabrica);
        _consultaDeVentas = new ConsultaDeVentas(fabrica);
        _clientes = new ServicioDeClientes(new ConsultaDeClientes(fabrica), new ClienteRepository(fabrica), TimeProvider.System);
        var productos = new ProductoRepository(fabrica);
        var producto = Producto.Crear(
            new DatosDeProducto(null, "Libreta", null, Money.De(10_000m), Money.De(40_000m), null), Ahora).Valor;
        await productos.AgregarAsync(producto, producto.RegistrarStockInicial(20, Ahora).Valor, Cancelacion);
        _libreta = producto.Id;
    }

    public ValueTask DisposeAsync() => _baseDeDatos.DisposeAsync();

    [Fact]
    public async Task Cartera_SumaPorClienteSinContarAnuladas()
    {
        Guid laura = (await _clientes.CrearAsync("Laura", "300", Cancelacion)).Valor;
        Guid marta = (await _clientes.CrearAsync("Marta", null, Cancelacion)).Valor;
        await _clientes.CrearAsync("Sin compras", null, Cancelacion);
        await VenderAsync(laura, abono: 10_000m);
        await VenderAsync(laura, abono: 40_000m);
        await VenderAsync(marta, abono: 0m);
        Guid anulada = await VenderAsync(marta, abono: 0m);
        await AnularAsync(anulada);

        var todos = await _clientes.BuscarAsync(new FiltroClientes(), Cancelacion);

        todos.Clientes.Select(c => (c.Nombre, c.Compras, c.TotalComprado, c.Debe)).ShouldBe(
        [
            ("Laura", 2, 80_000m, 30_000m),
            ("Marta", 1, 40_000m, 40_000m),
            ("Sin compras", 0, 0m, 0m),
        ]);
        todos.PorCobrar.ShouldBe(70_000m);
        todos.ClientesQueDeben.ShouldBe(2);
        var queDeben = await _clientes.BuscarAsync(new FiltroClientes(SoloQueDeben: true), Cancelacion);
        queDeben.Clientes.Select(c => c.Nombre).ShouldBe(["Marta", "Laura"]);
        (await _clientes.BuscarAsync(new FiltroClientes("MÁR"), Cancelacion)).Clientes.Single().Nombre.ShouldBe("Marta");

        var historial = await _consultaDeVentas.BuscarAsync(new FiltroVentas(ClienteId: marta), Cancelacion);
        historial.Ventas.Count.ShouldBe(2);
        historial.Ventas.Count(v => v.Anulada).ShouldBe(1);
    }

    [Fact]
    public async Task Clientes_NoSeRepitenYSoloSeBorranSinVentas()
    {
        Guid laura = (await _clientes.CrearAsync("Laura", null, Cancelacion)).Valor;
        Guid otra = (await _clientes.CrearAsync("Laura Pérez", null, Cancelacion)).Valor;
        await VenderAsync(laura, abono: 0m);

        (await _clientes.CrearAsync(" laura ", null, Cancelacion)).Error!.ShouldContain("Ya existe un cliente llamado");
        (await _clientes.EditarAsync(otra, "LAURA", null, Cancelacion)).Error!.ShouldContain("Ya existe");
        (await _clientes.EditarAsync(laura, "Laura Gómez", "3001234567", Cancelacion)).EsExitoso.ShouldBeTrue();
        (await _clientes.EliminarAsync(laura, Cancelacion)).Error.ShouldBe("Este cliente tiene ventas registradas y no se puede eliminar.");
        (await _clientes.EliminarAsync(otra, Cancelacion)).EsExitoso.ShouldBeTrue();

        var clientes = (await _clientes.BuscarAsync(new FiltroClientes(), Cancelacion)).Clientes;
        clientes.Single().ShouldSatisfyAllConditions(
            c => c.Nombre.ShouldBe("Laura Gómez"),
            c => c.Contacto.ShouldBe("3001234567"));
    }

    private async Task<Guid> VenderAsync(Guid clienteId, decimal abono)
    {
        await using var contexto = _baseDeDatos.NuevoContexto();
        var cliente = await contexto.Clientes.FindAsync([clienteId], Cancelacion);
        var productos = await _ventas.ObtenerProductosAsync([_libreta], Cancelacion);
        var datos = new DatosDeVenta(
            cliente, CatalogosIniciales.Tienda, CondicionDePago.Credito, null, CatalogosIniciales.Efectivo, Money.De(abono),
            [new LineaDeVenta(productos[_libreta], 1, Money.De(40_000m))]);
        var (venta, movimientos) = Venta.Registrar(datos, Ahora).Valor;
        await _ventas.RegistrarAsync(venta, [.. productos.Values], movimientos, Cancelacion);
        return venta.Id;
    }

    private async Task AnularAsync(Guid ventaId)
    {
        var venta = (await _ventas.ObtenerAsync(ventaId, Cancelacion))!;
        var productos = await _ventas.ObtenerProductosPorPresentacionAsync(
            venta.Lineas.Select(l => l.PresentacionId), Cancelacion);
        var movimientos = venta.Anular("Error", productos, Ahora).Valor;
        await _ventas.GuardarCambiosAsync(venta, [.. productos.Values], movimientos, Cancelacion);
    }
}
