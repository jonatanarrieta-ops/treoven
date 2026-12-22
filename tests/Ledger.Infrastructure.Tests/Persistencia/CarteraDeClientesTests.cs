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
    private static readonly DateOnly Hoy = new(2026, 12, 21);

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
        _clientes = new ServicioDeClientes(
            new ConsultaDeClientes(fabrica), new ClienteRepository(fabrica), new RelojFijo(Hoy.ToDateTime(new TimeOnly(9, 0))));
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

        todos.Clientes.Select(c => (c.Nombre, c.Compras, c.TotalComprado, c.Deuda?.Saldo ?? 0m)).ShouldBe(
        [
            ("Marta", 1, 40_000m, 40_000m),
            ("Laura", 2, 80_000m, 30_000m),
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

    [Fact]
    public async Task Buscar_CalculaLaDeudaSoloConLasVentasConSaldo()
    {
        Guid laura = (await _clientes.CrearAsync("Laura", null, Cancelacion)).Valor;
        await VenderAsync(laura, abono: 52_000m, precio: 112_000m, fecha: new DateTime(2026, 11, 1));
        await VenderAsync(laura, abono: 40_000m);

        var resultado = await _clientes.BuscarAsync(new FiltroClientes(), Cancelacion);

        var cliente = resultado.Clientes.Single();
        cliente.ClienteDesde.ShouldBe(new DateTime(2026, 12, 21, 9, 0, 0));
        cliente.UltimaCompra.ShouldBe(Ahora);
        cliente.Deuda.ShouldBe(new DeudaDeCliente(60_000m, 112_000m, 18, Ahora, null));
        cliente.Deuda!.PorcentajePagado.ShouldBe(46);
        cliente.Deuda.Vencida.ShouldBeFalse();
    }

    [Fact]
    public async Task Buscar_QuienDebeUnPeso_NoLlegaACien()
    {
        Guid laura = (await _clientes.CrearAsync("Laura", null, Cancelacion)).Valor;
        await VenderAsync(laura, abono: 999_999m, precio: 1_000_000m);

        var resultado = await _clientes.BuscarAsync(new FiltroClientes(), Cancelacion);

        resultado.Clientes.Single().Deuda!.PorcentajePagado.ShouldBe(99);
    }

    [Fact]
    public async Task Buscar_OrdenaPorDeudaYLuegoPorNombre()
    {
        Guid zoe = (await _clientes.CrearAsync("Zoe", null, Cancelacion)).Valor;
        Guid marta = (await _clientes.CrearAsync("Marta", null, Cancelacion)).Valor;
        Guid ana = (await _clientes.CrearAsync("Ana", null, Cancelacion)).Valor;
        await _clientes.CrearAsync("Beto", null, Cancelacion);
        await VenderAsync(zoe, abono: 0m);
        await VenderAsync(marta, abono: 10_000m);
        await VenderAsync(ana, abono: 10_000m);

        var resultado = await _clientes.BuscarAsync(new FiltroClientes(), Cancelacion);

        resultado.Clientes.Select(c => c.Nombre).ShouldBe(["Zoe", "Ana", "Marta", "Beto"]);
    }

    [Fact]
    public async Task Buscar_TomaLaFechaAcordadaMasProxima()
    {
        Guid laura = (await _clientes.CrearAsync("Laura", null, Cancelacion)).Valor;
        await VenderAsync(laura, abono: 0m, fechaAcordada: new DateOnly(2027, 1, 15));
        Guid proxima = await VenderAsync(laura, abono: 0m, fechaAcordada: new DateOnly(2026, 12, 30));
        await VenderAsync(laura, abono: 0m);
        await VenderAsync(laura, abono: 40_000m, fechaAcordada: new DateOnly(2026, 12, 10));

        var resultado = await _clientes.BuscarAsync(new FiltroClientes(), Cancelacion);

        resultado.Clientes.Single().Deuda!.FechaAcordada.ShouldBe(new DateOnly(2026, 12, 30));
        (await _consultaDeVentas.ObtenerDetalleAsync(proxima, Cancelacion))!.FechaAcordada.ShouldBe(new DateOnly(2026, 12, 30));
    }

    [Fact]
    public async Task Buscar_NoCuentaAbonosAnuladosNiVentasAnuladas()
    {
        Guid laura = (await _clientes.CrearAsync("Laura", null, Cancelacion)).Valor;
        Guid vigente = await VenderAsync(laura, abono: 0m, fecha: new DateTime(2026, 11, 1));
        await AbonarYAnularElAbonoAsync(vigente, new DateTime(2026, 12, 20));
        await AnularAsync(await VenderAsync(laura, abono: 5_000m, fechaAcordada: new DateOnly(2026, 12, 10)));

        var resultado = await _clientes.BuscarAsync(new FiltroClientes(), Cancelacion);

        resultado.Clientes.Single().Deuda.ShouldBe(new DeudaDeCliente(40_000m, 40_000m, 50, null, null));
        resultado.Clientes.Single().Compras.ShouldBe(1);
    }

    [Fact]
    public async Task Buscar_ElUltimoAbono_NoEsElDeUnaDeudaYaCerrada()
    {
        Guid laura = (await _clientes.CrearAsync("Laura", null, Cancelacion)).Valor;
        await VenderAsync(laura, abono: 40_000m, fecha: new DateTime(2026, 9, 3, 10, 0, 0));
        await VenderAsync(laura, abono: 0m, fecha: new DateTime(2026, 12, 18, 10, 0, 0));

        var resultado = await _clientes.BuscarAsync(new FiltroClientes(), Cancelacion);

        resultado.Clientes.Single().Deuda.ShouldBe(new DeudaDeCliente(40_000m, 40_000m, 3, null, null));
    }

    [Fact]
    public async Task Editar_ConElContactoVacio_LoBorra()
    {
        Guid laura = (await _clientes.CrearAsync("Laura", "300", Cancelacion)).Valor;

        (await _clientes.EditarAsync(laura, "Laura", string.Empty, Cancelacion)).EsExitoso.ShouldBeTrue();

        (await _clientes.BuscarAsync(new FiltroClientes(), Cancelacion)).Clientes.Single().Contacto.ShouldBeNull();
    }

    // Una compra de contado se paga en el momento: no es un abono a lo que ya debía.
    [Fact]
    public async Task Buscar_UnaVentaDeContado_NoCuentaComoAbono()
    {
        Guid laura = (await _clientes.CrearAsync("Laura", null, Cancelacion)).Valor;
        await VenderAsync(laura, abono: 10_000m, fecha: new DateTime(2026, 11, 1));
        await VenderAsync(laura, abono: 0m, fecha: new DateTime(2026, 12, 20), condicion: CondicionDePago.Contado);

        var resultado = await _clientes.BuscarAsync(new FiltroClientes(), Cancelacion);

        var cliente = resultado.Clientes.Single();
        cliente.Deuda.ShouldBe(new DeudaDeCliente(30_000m, 40_000m, 50, new DateTime(2026, 11, 1), null));
        cliente.Compras.ShouldBe(2);
        cliente.UltimaCompra.ShouldBe(new DateTime(2026, 12, 20));
        resultado.ClientesVencidos.ShouldBe(1);
    }

    [Fact]
    public async Task Buscar_ElResumenNoDependeDelFiltro()
    {
        Guid laura = (await _clientes.CrearAsync("Laura", null, Cancelacion)).Valor;
        Guid marta = (await _clientes.CrearAsync("Marta", null, Cancelacion)).Valor;
        await VenderAsync(laura, abono: 0m, fecha: new DateTime(2026, 11, 1));
        await VenderAsync(marta, abono: 10_000m);

        var resultado = await _clientes.BuscarAsync(new FiltroClientes("Marta", SoloQueDeben: true), Cancelacion);

        resultado.Clientes.Single().Nombre.ShouldBe("Marta");
        resultado.PorCobrar.ShouldBe(70_000m);
        resultado.ClientesQueDeben.ShouldBe(2);
        resultado.ClientesVencidos.ShouldBe(1);
    }

    private async Task AbonarYAnularElAbonoAsync(Guid ventaId, DateTime fecha)
    {
        var venta = (await _ventas.ObtenerAsync(ventaId, Cancelacion))!;
        var pago = venta.RegistrarAbono(Money.De(1_000m), CatalogosIniciales.Efectivo, DateOnly.FromDateTime(fecha), fecha).Valor;
        venta.AnularAbono(pago.Id, "Error", fecha);
        await _ventas.GuardarCambiosAsync(venta, [], [], Cancelacion);
    }

    private async Task<Guid> VenderAsync(
        Guid clienteId, decimal abono, decimal precio = 40_000m, DateTime? fecha = null, DateOnly? fechaAcordada = null,
        CondicionDePago condicion = CondicionDePago.Credito)
    {
        await using var contexto = _baseDeDatos.NuevoContexto();
        var cliente = await contexto.Clientes.FindAsync([clienteId], Cancelacion);
        var productos = await _ventas.ObtenerProductosAsync([_libreta], Cancelacion);
        var datos = new DatosDeVenta(
            cliente, CatalogosIniciales.Tienda, condicion, null, CatalogosIniciales.Efectivo, Money.De(abono),
            [new LineaDeVenta(productos[_libreta], 1, Money.De(precio))], fechaAcordada);
        var (venta, movimientos) = Venta.Registrar(datos, fecha ?? Ahora).Valor;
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

    private sealed class RelojFijo(DateTime ahora) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => new(ahora, TimeSpan.Zero);
    }
}
