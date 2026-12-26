using Treoven.Application.Productos;
using Treoven.Domain.Common;
using Treoven.Domain.Productos;
using Treoven.Domain.Ventas;
using Treoven.Infrastructure.Persistencia.Configuraciones;
using Treoven.Infrastructure.Persistencia.Repositorios;

namespace Treoven.Infrastructure.Tests.Persistencia;

public sealed class ConsultaDeBodegaTests : IAsyncLifetime
{
    private static readonly DateOnly Hoy = new(2026, 12, 22);

    private BaseDeDatosEnMemoria _baseDeDatos = null!;
    private ProductoRepository _productos = null!;
    private VentaRepository _ventas = null!;
    private ConsultaDeBodega _consulta = null!;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        _productos = new ProductoRepository(_baseDeDatos.ComoFabrica());
        _ventas = new VentaRepository(_baseDeDatos.ComoFabrica());
        _consulta = new ConsultaDeBodega(_baseDeDatos.ComoFabrica());
    }

    public ValueTask DisposeAsync() => _baseDeDatos.DisposeAsync();

    [Fact]
    public async Task Listar_ConDosVentas_SaleUnaSolaVezConLaUltima()
    {
        Guid jean = await CrearAsync("Jean", creadoHace: 90);
        await VenderAsync(jean, 2, hace: 10);
        await VenderAsync(jean, 1, hace: 3);

        var producto = (await ListarAsync()).ShouldHaveSingleItem();

        producto.UltimaVenta.ShouldBe(Hace(3));
        producto.VendidasEnElPeriodo.ShouldBe(3);
        producto.Quieto.ShouldBeFalse();
    }

    [Fact]
    public async Task Listar_LaUltimaVentaIgnoraLasAnuladas()
    {
        Guid jean = await CrearAsync("Jean", creadoHace: 90);
        await VenderAsync(jean, 1, hace: 70);
        await AnularAsync(await VenderAsync(jean, 4, hace: 1));

        var producto = (await ListarAsync()).Single();

        producto.UltimaVenta.ShouldBe(Hace(70));
        producto.VendidasEnElPeriodo.ShouldBe(0);
        producto.Quieto.ShouldBeTrue();
    }

    [Fact]
    public async Task Listar_LasUnidadesSonSoloDeLosUltimosSesentaDias()
    {
        Guid jean = await CrearAsync("Jean", creadoHace: 200);
        await VenderAsync(jean, 5, hace: 60);
        await VenderAsync(jean, 2, hace: 59);

        (await ListarAsync()).Single().VendidasEnElPeriodo.ShouldBe(2);
    }

    [Fact]
    public async Task Listar_SinVentas_SeCuentaDesdeQueSeCreo()
    {
        await CrearAsync("Nuevo", creadoHace: 0);
        await CrearAsync("Viejo", creadoHace: 60);
        await CrearAsync("Agotado", creadoHace: 60, stock: 0);

        var productos = await ListarAsync();

        productos.ShouldAllBe(p => p.UltimaVenta == null && p.VendidasEnElPeriodo == 0);
        productos.Where(p => p.Quieto).Select(p => p.Producto.Nombre).ShouldBe(["Viejo"]);
        productos.Single(p => p.Producto.Nombre == "Nuevo").Creado.ShouldBe(Hace(0));
    }

    [Fact]
    public async Task Listar_TraeTambienLosInactivos_QueNuncaEstanQuietos()
    {
        await CrearAsync("Jean", creadoHace: 90, activo: false);

        var producto = (await ListarAsync()).Single();

        producto.Producto.Activo.ShouldBeFalse();
        producto.Quieto.ShouldBeFalse();
    }

    [Fact]
    public async Task Listar_TraeLaCategoriaYLosValoresEnPesos_PorNombre()
    {
        Guid jeans = await _baseDeDatos.CrearCategoriaAsync("Jeans");
        await CrearAsync("Zapato", creadoHace: 1);
        await CrearAsync("Jean", creadoHace: 1, categoria: jeans);

        var productos = await ListarAsync();

        productos.Select(p => (p.Producto.Nombre, p.Producto.Categoria)).ShouldBe([("Jean", "Jeans"), ("Zapato", null)]);
        productos[0].Producto.Costo.ShouldBe(48_500m);
        productos[0].Producto.StockActual.ShouldBe(20);
        (productos[0].Ganancia, productos[0].GananciaBaja).ShouldBe((45, false));
    }

    private static DateTime Hace(int dias) => Hoy.AddDays(-dias).ToDateTime(new TimeOnly(9, 0));

    private Task<IReadOnlyList<ProductoEnBodega>> ListarAsync() => _consulta.ListarAsync(Hoy, Cancelacion);

    private async Task<Guid> CrearAsync(
        string nombre, int creadoHace, int stock = 20, bool activo = true, Guid? categoria = null)
    {
        var fecha = Hace(creadoHace);
        var producto = Producto.Crear(
            new DatosDeProducto(null, nombre, categoria, Money.De(48_500m), Money.De(89_000m), null), fecha).Valor;
        var movimiento = stock > 0 ? producto.RegistrarStockInicial(stock, fecha).Valor : null;
        if (!activo)
        {
            producto.Desactivar();
        }

        await _productos.AgregarAsync(producto, movimiento, Cancelacion);
        return producto.Id;
    }

    private async Task<Guid> VenderAsync(Guid productoId, int cantidad, int hace)
    {
        var productos = await _ventas.ObtenerProductosAsync([productoId], Cancelacion);
        var datos = new DatosDeVenta(
            null, CatalogosIniciales.Tienda, CondicionDePago.Contado, null, FormasDePrueba.Efectivo, Money.Cero,
            [new LineaDeVenta(productos[productoId], cantidad, Money.De(89_000m))]);
        var (venta, movimientos) = Venta.Registrar(datos, Hace(hace)).Valor;
        await _ventas.RegistrarAsync(venta, [.. productos.Values], movimientos, Cancelacion);
        return venta.Id;
    }

    private async Task AnularAsync(Guid ventaId)
    {
        var venta = (await _ventas.ObtenerAsync(ventaId, Cancelacion))!;
        var productos = await _ventas.ObtenerProductosPorPresentacionAsync(venta.Lineas.Select(l => l.PresentacionId), Cancelacion);
        var movimientos = venta.Anular("Devolución", productos, Hace(0)).Valor;
        await _ventas.GuardarCambiosAsync(venta, [.. productos.Values], movimientos, Cancelacion);
    }
}
