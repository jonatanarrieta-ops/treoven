using Treoven.Application.Productos;
using Treoven.Application.Ventas;
using Treoven.Domain.Common;
using Treoven.Domain.Inventario;
using Treoven.Domain.Productos;
using Treoven.Domain.Ventas;
using Treoven.Infrastructure.Persistencia.Configuraciones;
using Treoven.Infrastructure.Persistencia.Repositorios;

namespace Treoven.Infrastructure.Tests.Persistencia;

public sealed class ConsultaDeVentasTests : IAsyncLifetime
{
    private static readonly Guid Tienda = CatalogosIniciales.Tienda;
    private static readonly FormaDePago Efectivo = FormasDePrueba.Efectivo;
    private static readonly FormaDePago Nequi = FormasDePrueba.Nequi;

    private BaseDeDatosEnMemoria _baseDeDatos = null!;
    private VentaRepository _ventas = null!;
    private ConsultaDeVentas _consulta = null!;
    private InventarioRepository _inventario = null!;
    private Guid _libreta;
    private Guid _termo;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        _ventas = new VentaRepository(_baseDeDatos.ComoFabrica());
        _consulta = new ConsultaDeVentas(_baseDeDatos.ComoFabrica());
        _inventario = new InventarioRepository(_baseDeDatos.ComoFabrica());
        var productos = new ProductoRepository(_baseDeDatos.ComoFabrica());
        _libreta = await CrearProductoAsync(productos, "Libreta larga");
        _termo = await CrearProductoAsync(productos, "Termo acero");
    }

    public ValueTask DisposeAsync() => _baseDeDatos.DisposeAsync();

    [Fact]
    public async Task Buscar_FiltraPorEstadoFechasYTextoYCalculaTotales()
    {
        Guid pagada = await VenderAsync("Laura", new DateTime(2026, 11, 30, 18, 0, 0), credito: false);
        Guid conSaldo = await VenderAsync("María José", new DateTime(2026, 12, 2, 9, 0, 0), credito: true, abono: 10_000m);
        Guid otra = await VenderAsync(null, new DateTime(2026, 12, 2, 23, 59, 0), credito: false);

        var todas = await _consulta.BuscarAsync(new FiltroVentas(), Cancelacion);
        todas.Ventas.Select(v => v.Id).ShouldBe([otra, conSaldo, pagada]);
        todas.TotalVendido.ShouldBe(3 * 66_000m);
        todas.PorCobrar.ShouldBe(56_000m);
        todas.ClientesQueDeben.ShouldBe(1);

        var resumen = todas.Ventas[1];
        resumen.Productos.ShouldBe("Libreta larga, Termo acero");
        resumen.Canal.ShouldBe("Tienda");
        resumen.Abonado.ShouldBe(10_000m);
        resumen.Estado.ShouldBe(EstadoVenta.ConSaldo);

        (await _consulta.BuscarAsync(new FiltroVentas(Estado: EstadoVenta.ConSaldo), Cancelacion)).Ventas
            .Single().Id.ShouldBe(conSaldo);
        (await _consulta.BuscarAsync(new FiltroVentas("MARIA"), Cancelacion)).Ventas.Single().Id.ShouldBe(conSaldo);
        todas.Ventas.Select(v => v.Numero).ShouldBe([3, 2, 1]);
        (await _consulta.BuscarAsync(new FiltroVentas("#2"), Cancelacion)).Ventas.Single().Id.ShouldBe(conSaldo);
        (await _consulta.BuscarAsync(new FiltroVentas(" 1 "), Cancelacion)).Ventas.Single().Id.ShouldBe(pagada);
        (await _consulta.BuscarAsync(new FiltroVentas($"#{pagada}"), Cancelacion)).Ventas.ShouldBeEmpty();
        (await _consulta.ObtenerDetalleAsync(otra, Cancelacion))!.Numero.ShouldBe(3);
        var diciembre = await _consulta.BuscarAsync(
            new FiltroVentas(Desde: new DateOnly(2026, 12, 1), Hasta: new DateOnly(2026, 12, 2)), Cancelacion);
        diciembre.Ventas.Select(v => v.Id).ShouldBe([otra, conSaldo]);
        diciembre.TotalVendido.ShouldBe(2 * 66_000m);
        diciembre.PorCobrar.ShouldBe(56_000m);
    }

    [Fact]
    public async Task Buscar_TraeHastaTresFotosPorVenta()
    {
        var productos = new ProductoRepository(_baseDeDatos.ComoFabrica());
        Guid conFoto = await CrearProductoAsync(productos, "Gorra plana", "gorra");
        Guid cuarto = await CrearProductoAsync(productos, "Gafas aviador", "gafas");
        var fecha = new DateTime(2026, 12, 2, 9, 0, 0);
        await VenderLineasAsync(fecha, (_libreta, 1), (conFoto, 1), (_termo, 1), (cuarto, 1));
        await VenderLineasAsync(fecha.AddHours(1), (cuarto, 1));

        var ventas = (await _consulta.BuscarAsync(new FiltroVentas(), Cancelacion)).Ventas;

        ventas[0].Muestra.ShouldBe([new ProductoDeMuestra("Gafas aviador", "gafas")]);
        ventas[1].Muestra.ShouldBe(
        [
            new ProductoDeMuestra("Libreta larga", null),
            new ProductoDeMuestra("Gorra plana", "gorra"),
            new ProductoDeMuestra("Termo acero", null),
        ]);
    }

    [Fact]
    public async Task Buscar_ResumeLosProductos()
    {
        var productos = new ProductoRepository(_baseDeDatos.ComoFabrica());
        Guid jean = await CrearProductoAsync(productos, "Jean clásico azul");
        Guid bermuda = await CrearProductoAsync(productos, "Bermuda drill");
        Guid gorra = await CrearProductoAsync(productos, "Gorra plana");
        Guid zapato = await CrearProductoAsync(productos, "Zapato casual");
        Guid gafas = await CrearProductoAsync(productos, "Gafas aviador");
        var fecha = new DateTime(2026, 12, 2, 9, 0, 0);
        await VenderLineasAsync(fecha, (jean, 2));
        await VenderLineasAsync(fecha.AddHours(1), (bermuda, 1), (gorra, 1));
        await VenderLineasAsync(fecha.AddHours(2), (zapato, 1), (gafas, 1), (jean, 1));

        var ventas = (await _consulta.BuscarAsync(new FiltroVentas(), Cancelacion)).Ventas;

        ventas.Select(v => v.Productos).ShouldBe(
            ["Zapato casual, Gafas aviador y 1 más", "Bermuda drill, Gorra plana", "Jean clásico azul × 2"]);
    }

    [Fact]
    public async Task AbonoYAnulacion_SeGuardanYSeVenEnElDetalle()
    {
        Guid id = await VenderAsync("Laura", new DateTime(2026, 12, 1, 10, 0, 0), credito: true, abono: 6_000m);

        var venta = (await _ventas.ObtenerAsync(id, Cancelacion))!;
        venta.RegistrarAbono(Money.De(20_000m), Nequi, new DateOnly(2026, 12, 2), new DateTime(2026, 12, 3, 9, 0, 0));
        venta.AnularAbono(venta.Pagos[0].Id, "Error al digitar", new DateTime(2026, 12, 3, 9, 5, 0));
        await _ventas.GuardarCambiosAsync(venta, [], [], Cancelacion);

        var detalle = (await _consulta.ObtenerDetalleAsync(id, Cancelacion))!;
        detalle.Saldo.ShouldBe(46_000m);
        detalle.Pagos.Select(p => (p.Monto, p.Metodo, p.Anulado)).ShouldBe(
            [(6_000m, "Efectivo", true), (20_000m, "Nequi", false)]);
        detalle.Pagos[0].MotivoAnulacion.ShouldBe("Error al digitar");
        detalle.Lineas.Select(l => l.Producto).ShouldBe(["Libreta larga", "Termo acero"]);

        var paraAnular = (await _ventas.ObtenerAsync(id, Cancelacion))!;
        var productos = await _ventas.ObtenerProductosPorPresentacionAsync(
            paraAnular.Lineas.Select(l => l.PresentacionId), Cancelacion);
        var movimientos = paraAnular.Anular("Devolución", productos, new DateTime(2026, 12, 3, 10, 0, 0)).Valor;
        await _ventas.GuardarCambiosAsync(paraAnular, [.. productos.Values], movimientos, Cancelacion);

        (await _consulta.ObtenerDetalleAsync(id, Cancelacion))!.ShouldSatisfyAllConditions(
            d => d.Anulada.ShouldBeTrue(),
            d => d.MotivoAnulacion.ShouldBe("Devolución"));
        (await _inventario.ListarMovimientosAsync(_libreta, null, null, Cancelacion))[0].Tipo
            .ShouldBe(TipoMovimiento.DevolucionAnulacionVenta);
        var resultado = await _consulta.BuscarAsync(new FiltroVentas(), Cancelacion);
        resultado.Ventas.Single().Estado.ShouldBe(EstadoVenta.Anulada);
        resultado.TotalVendido.ShouldBe(0m);
        resultado.PorCobrar.ShouldBe(0m);
        (await _consulta.BuscarAsync(new FiltroVentas(Estado: EstadoVenta.Anulada), Cancelacion)).Ventas.Count.ShouldBe(1);
    }

    [Fact]
    public async Task ObtenerDetalle_TraeCuandoSeRegistroYSeAnuloCadaPago()
    {
        var vendida = new DateTime(2026, 12, 1, 10, 0, 0);
        var registrado = new DateTime(2026, 12, 3, 9, 0, 0);
        var anulado = new DateTime(2026, 12, 4, 8, 30, 0);
        Guid id = await VenderAsync("Laura", vendida, credito: true, abono: 6_000m);
        var venta = (await _ventas.ObtenerAsync(id, Cancelacion))!;
        var abono = venta.RegistrarAbono(Money.De(20_000m), Nequi, new DateOnly(2026, 12, 2), registrado).Valor;
        venta.AnularAbono(abono.Id, "Error al digitar", anulado).EsExitoso.ShouldBeTrue();
        await _ventas.GuardarCambiosAsync(venta, [], [], Cancelacion);

        var detalle = (await _consulta.ObtenerDetalleAsync(id, Cancelacion))!;

        detalle.Pagos.Select(p => (p.Fecha, p.Registrado, p.FechaAnulacion)).ShouldBe(
            [(vendida, vendida, null), (new DateTime(2026, 12, 2), registrado, anulado)]);
        detalle.Pagos.Select(p => p.EsDeLaVenta(detalle)).ShouldBe([true, false]);
    }

    private static async Task<Guid> CrearProductoAsync(ProductoRepository repositorio, string nombre, string? imagenId = null)
    {
        var producto = Producto.Crear(
            new DatosDeProducto(null, nombre, null, Money.De(10_000m), Money.De(33_000m), null), new DateTime(2026, 11, 1)).Valor;
        if (imagenId is not null)
        {
            producto.CambiarImagen(imagenId, new DateTime(2026, 11, 1));
        }

        await repositorio.AgregarAsync(producto, producto.RegistrarStockInicial(10, new DateTime(2026, 11, 1)).Valor, Cancelacion);
        return producto.Id;
    }

    private async Task<Guid> VenderAsync(string? cliente, DateTime fecha, bool credito, decimal abono = 0m)
    {
        var existente = cliente is null ? null : await _ventas.BuscarClienteAsync(TextoDeBusqueda.Normalizar(cliente), Cancelacion);
        var elegido = cliente is null ? null : existente ?? Cliente.Crear(cliente, null, fecha).Valor;
        var productos = await _ventas.ObtenerProductosAsync([_libreta, _termo], Cancelacion);
        var datos = new DatosDeVenta(
            elegido, Tienda, credito ? CondicionDePago.Credito : CondicionDePago.Contado, null, Efectivo,
            Money.De(abono),
            [new LineaDeVenta(productos[_libreta], 1, Money.De(33_000m)), new LineaDeVenta(productos[_termo], 1, Money.De(33_000m))]);
        var (venta, movimientos) = Venta.Registrar(datos, fecha).Valor;
        await _ventas.RegistrarAsync(venta, [.. productos.Values], movimientos, Cancelacion);
        return venta.Id;
    }

    private async Task VenderLineasAsync(DateTime fecha, params (Guid Producto, int Cantidad)[] lineas)
    {
        var productos = await _ventas.ObtenerProductosAsync([.. lineas.Select(l => l.Producto)], Cancelacion);
        var datos = new DatosDeVenta(
            null, Tienda, CondicionDePago.Contado, null, Efectivo, Money.Cero,
            [.. lineas.Select(l => new LineaDeVenta(productos[l.Producto], l.Cantidad, Money.De(33_000m)))]);
        var (venta, movimientos) = Venta.Registrar(datos, fecha).Valor;
        await _ventas.RegistrarAsync(venta, [.. productos.Values], movimientos, Cancelacion);
    }
}
