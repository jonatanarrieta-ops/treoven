using Treoven.Domain.Common;
using Treoven.Domain.Inventario;
using Treoven.Domain.Productos;
using Treoven.Domain.Ventas;
using Treoven.Infrastructure.Persistencia.Configuraciones;
using Treoven.Infrastructure.Persistencia.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace Treoven.Infrastructure.Tests.Persistencia;

public sealed class VentaRepositoryTests : IAsyncLifetime
{
    private static readonly Guid Tienda = CatalogosIniciales.Tienda;
    private static readonly FormaDePago Efectivo = FormasDePrueba.Efectivo;
    private static readonly DateTime Ahora = new(2026, 12, 3, 10, 0, 0);

    private BaseDeDatosEnMemoria _baseDeDatos = null!;
    private VentaRepository _ventas = null!;
    private ProductoRepository _productos = null!;
    private InventarioRepository _inventario = null!;
    private Guid _libreta;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        _ventas = new VentaRepository(_baseDeDatos.ComoFabrica());
        _productos = new ProductoRepository(_baseDeDatos.ComoFabrica());
        _inventario = new InventarioRepository(_baseDeDatos.ComoFabrica());

        var producto = Producto.Crear(
            new DatosDeProducto("LIB-01", "Libreta larga", null, Money.De(15_000m), Money.De(48_000m), null), Ahora).Valor;
        var stockInicial = producto.RegistrarStockInicial(5, Ahora).Valor;
        await _productos.AgregarAsync(producto, stockInicial, Cancelacion);
        _libreta = producto.Id;
    }

    public ValueTask DisposeAsync() => _baseDeDatos.DisposeAsync();

    [Fact]
    public async Task Registrar_GuardaVentaLineasPagoClienteStockYKardex()
    {
        Guid id = await RegistrarAsync(ClienteNuevo("Laura"), CondicionDePago.Credito, abono: 10_000m, cantidad: 2);

        (await _productos.ObtenerAsync(_libreta, Cancelacion))!.StockActual.ShouldBe(3);
        var kardex = await _inventario.ListarMovimientosAsync(_libreta, null, null, Cancelacion);
        kardex[0].ShouldSatisfyAllConditions(
            m => m.Tipo.ShouldBe(TipoMovimiento.SalidaVenta),
            m => m.NumeroVenta.ShouldBe(1),
            m => m.CostoResultante.ShouldBe(15_000m));

        await using var contexto = _baseDeDatos.NuevoContexto();
        var venta = await contexto.Ventas.AsNoTracking()
            .Include(v => v.Lineas).Include(v => v.Pagos).Include(v => v.Cliente)
            .SingleAsync(v => v.Id == id, Cancelacion);
        venta.Cliente!.Nombre.ShouldBe("Laura");
        venta.TotalBruto.ShouldBe(Money.De(96_000m));
        venta.Saldo.ShouldBe(Money.De(86_000m));
        venta.Lineas.Single().ShouldSatisfyAllConditions(
            l => l.NombreProducto.ShouldBe("Libreta larga"),
            l => l.CostoUnitario.ShouldBe(Money.De(15_000m)));
        venta.Pagos.Single().Monto.ShouldBe(Money.De(10_000m));
        var salida = await contexto.MovimientosInventario.AsNoTracking()
            .SingleAsync(m => m.Tipo == TipoMovimiento.SalidaVenta, Cancelacion);
        salida.CostoUnitario.ShouldBe(Money.De(15_000m));
    }

    [Fact]
    public async Task Registrar_ConClienteExistente_NoLoDuplica()
    {
        await RegistrarAsync(ClienteNuevo("Laura"), CondicionDePago.Contado);
        var existente = await _ventas.BuscarClienteAsync("laura", Cancelacion);

        await RegistrarAsync(existente, CondicionDePago.Contado);

        (await _ventas.ListarClientesAsync(Cancelacion)).Count.ShouldBe(1);
    }

    [Fact]
    public async Task GuardarCambios_InsertaElClienteYElAbonoNuevosYActualizaLaVenta()
    {
        Guid id = await RegistrarAsync(ClienteNuevo("Laura"), CondicionDePago.Credito, abono: 10_000m);
        var venta = (await _ventas.ObtenerAsync(id, Cancelacion))!;
        venta.CambiarDatos(ClienteNuevo("Marta"), Tienda, null, null, default).EsExitoso.ShouldBeTrue();
        venta.RegistrarAbono(Money.De(6_000m), Efectivo, DateOnly.FromDateTime(Ahora), Ahora).EsExitoso.ShouldBeTrue();

        await _ventas.GuardarCambiosAsync(venta, [], [], Cancelacion);

        var guardada = (await _ventas.ObtenerAsync(id, Cancelacion))!;
        guardada.Cliente!.Nombre.ShouldBe("Marta");
        guardada.Pagos.Select(p => p.Monto).ShouldBe([Money.De(10_000m), Money.De(6_000m)], ignoreOrder: true);
        guardada.Saldo.ShouldBe(Money.De(32_000m));
        (await _ventas.ListarClientesAsync(Cancelacion)).Count.ShouldBe(2);
    }

    // La caja del día separa las ventas de los abonos comparando estos dos momentos ya guardados.
    [Fact]
    public async Task Pagos_GuardanCuandoSeRegistraronYSiFueronEnEfectivo()
    {
        Guid id = await RegistrarAsync(ClienteNuevo("Laura"), CondicionDePago.Credito, abono: 10_000m);
        var venta = (await _ventas.ObtenerAsync(id, Cancelacion))!;
        var despues = Ahora.AddDays(2).AddTicks(1_234_567);
        venta.RegistrarAbono(Money.De(6_000m), FormasDePrueba.Nequi, DateOnly.FromDateTime(Ahora).AddDays(1), despues)
            .EsExitoso.ShouldBeTrue();

        await _ventas.GuardarCambiosAsync(venta, [], [], Cancelacion);

        var guardada = (await _ventas.ObtenerAsync(id, Cancelacion))!;
        guardada.Pagos.OrderBy(p => p.Registrado).Select(p => (p.Registrado, p.EnEfectivo)).ShouldBe(
            [(guardada.Fecha, true), (despues, false)]);
    }

    [Fact]
    public async Task Numero_EsConsecutivoYNoCambiaAlEditarNiAlAnular()
    {
        Guid primera = await RegistrarAsync(null, CondicionDePago.Contado);
        Guid segunda = await RegistrarAsync(ClienteNuevo("Laura"), CondicionDePago.Credito);

        var editada = (await _ventas.ObtenerAsync(primera, Cancelacion))!;
        editada.Numero.ShouldBe(1);
        editada.CambiarDatos(ClienteNuevo("Marta"), Tienda, null, null, default).EsExitoso.ShouldBeTrue();
        await _ventas.GuardarCambiosAsync(editada, [], [], Cancelacion);

        var anulada = (await _ventas.ObtenerAsync(segunda, Cancelacion))!;
        anulada.Numero.ShouldBe(2);
        var productos = await _ventas.ObtenerProductosPorPresentacionAsync(
            anulada.Lineas.Select(l => l.PresentacionId), Cancelacion);
        var devolucion = anulada.Anular("Error", productos, Ahora).Valor;
        await _ventas.GuardarCambiosAsync(anulada, [.. productos.Values], devolucion, Cancelacion);

        Guid tercera = await RegistrarAsync(null, CondicionDePago.Contado);

        (await _ventas.ObtenerAsync(primera, Cancelacion))!.Numero.ShouldBe(1);
        (await _ventas.ObtenerAsync(segunda, Cancelacion))!.ShouldSatisfyAllConditions(
            v => v.Anulada.ShouldBeTrue(), v => v.Numero.ShouldBe(2));
        (await _ventas.ObtenerAsync(tercera, Cancelacion))!.Numero.ShouldBe(3);
    }

    [Fact]
    public async Task NumeroRepetidoOSinAsignar_LoRechazaLaBaseDeDatos()
    {
        await RegistrarAsync(null, CondicionDePago.Contado);

        var repetida = await VentaSinGuardarAsync();
        repetida.AsignarNumero(1);
        var excepcion = await Should.ThrowAsync<DbUpdateException>(() => InsertarDirectoAsync(repetida));
        excepcion.InnerException!.Message.ShouldContain("UNIQUE");

        var sinNumero = await VentaSinGuardarAsync();
        excepcion = await Should.ThrowAsync<DbUpdateException>(() => InsertarDirectoAsync(sinNumero));
        excepcion.InnerException!.Message.ShouldContain("CK_Venta_Numero");
    }

    [Fact]
    public async Task ClienteRepetido_LoRechazaLaBaseDeDatos()
    {
        await RegistrarAsync(ClienteNuevo("Laura"), CondicionDePago.Contado);

        await Should.ThrowAsync<DbUpdateException>(() => RegistrarAsync(ClienteNuevo("LAURA"), CondicionDePago.Contado));
    }

    [Fact]
    public async Task Opciones_TraeSoloCanalesYMetodosActivos()
    {
        await using (var contexto = _baseDeDatos.NuevoContexto())
        {
            (await contexto.CanalesVenta.SingleAsync(c => c.Nombre == "Redes sociales", Cancelacion)).Desactivar();
            await contexto.SaveChangesAsync(Cancelacion);
        }

        var canales = await _ventas.ListarCanalesActivosAsync(Cancelacion);
        var metodos = await _ventas.ListarMetodosPagoActivosAsync(Cancelacion);

        canales.Select(c => c.Nombre).ShouldBe(["Tienda", "WhatsApp"]);
        metodos.Select(m => m.Nombre).ShouldBe(["Efectivo", "Nequi", "Daviplata", "Transferencia", "Tarjeta"]);
        metodos.Select(m => m.EsEfectivo).ShouldBe([true, false, false, false, false]);
    }

    private static Cliente ClienteNuevo(string nombre) => Cliente.Crear(nombre, null, Ahora).Valor;

    private async Task<Venta> VentaSinGuardarAsync()
    {
        var productos = await _ventas.ObtenerProductosAsync([_libreta], Cancelacion);
        var datos = new DatosDeVenta(
            null, Tienda, CondicionDePago.Contado, null, Efectivo, Money.Cero,
            [new LineaDeVenta(productos[_libreta], 1, Money.De(48_000m))]);
        return Venta.Registrar(datos, Ahora).Valor.Venta;
    }

    // Sin pasar por el repositorio, que es el que da el número.
    private async Task InsertarDirectoAsync(Venta venta)
    {
        await using var contexto = _baseDeDatos.NuevoContexto();
        contexto.Ventas.Add(venta);
        await contexto.SaveChangesAsync(Cancelacion);
    }

    private async Task<Guid> RegistrarAsync(
        Cliente? cliente, CondicionDePago condicion, decimal abono = 0m, int cantidad = 1)
    {
        var productos = await _ventas.ObtenerProductosAsync([_libreta], Cancelacion);
        var datos = new DatosDeVenta(
            cliente, Tienda, condicion, null, Efectivo, Money.De(abono),
            [new LineaDeVenta(productos[_libreta], cantidad, Money.De(48_000m))]);
        var (venta, movimientos) = Venta.Registrar(datos, Ahora).Valor;

        await _ventas.RegistrarAsync(venta, [.. productos.Values], movimientos, Cancelacion);
        return venta.Id;
    }
}
