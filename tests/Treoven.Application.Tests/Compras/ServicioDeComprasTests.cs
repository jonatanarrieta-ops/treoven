using Treoven.Application.Compras;
using Treoven.Application.Productos;
using Treoven.Domain.Common;
using Treoven.Domain.Compras;
using Treoven.Domain.Inventario;
using Treoven.Domain.Productos;

namespace Treoven.Application.Tests.Compras;

public sealed class ServicioDeComprasTests
{
    private static readonly DateOnly Hoy = new(2026, 12, 3);

    private readonly ComprasEnMemoria _repositorio = new();
    private readonly ServicioDeCompras _servicio;

    public ServicioDeComprasTests() => _servicio = new ServicioDeCompras(_repositorio, TimeProvider.System);

    private Guid _producto;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    private NuevaCompra Compra(string proveedor = "Temu", string? contacto = null, params LineaNueva[] lineas) =>
        new(proveedor, contacto, Hoy, null, 0m, lineas.Length > 0 ? lineas : [new LineaNueva(_producto, 6, 15_600m)]);

    [Fact]
    public async Task Registrar_ProveedorNuevo_LoCreaYSubeElStock()
    {
        _producto = _repositorio.AgregarProducto(costo: 14_900m);

        var resultado = await _servicio.RegistrarAsync(Compra(), Cancelacion);

        var compra = _repositorio.Compras.Single();
        resultado.Valor.ShouldBe(new CompraRegistrada(compra.Id, 1));
        compra.Proveedor.Nombre.ShouldBe("Temu");
        _repositorio.Productos[_producto].StockActual.ShouldBe(6);
        _repositorio.Movimientos.Single().Tipo.ShouldBe(TipoMovimiento.EntradaCompra);
    }

    [Fact]
    public async Task Registrar_MismoProveedorEscritoDistinto_NoLoDuplica()
    {
        _producto = _repositorio.AgregarProducto(costo: 14_900m);
        await _servicio.RegistrarAsync(Compra("Temu"), Cancelacion);

        await _servicio.RegistrarAsync(Compra(" TEMU "), Cancelacion);

        _repositorio.Compras.Select(c => c.Proveedor).Distinct().Count().ShouldBe(1);
    }

    [Fact]
    public async Task Registrar_ProveedorExistenteConContactoNuevo_LoActualiza()
    {
        _producto = _repositorio.AgregarProducto(costo: 14_900m);
        await _servicio.RegistrarAsync(Compra("Distribuidora", null), Cancelacion);

        await _servicio.RegistrarAsync(Compra("distribuidora", "3001234567"), Cancelacion);

        _repositorio.Compras[0].Proveedor.Contacto.ShouldBe("3001234567");
    }

    [Fact]
    public async Task Registrar_SinProveedor_Falla()
    {
        _producto = _repositorio.AgregarProducto(costo: 14_900m);

        (await _servicio.RegistrarAsync(Compra(" "), Cancelacion)).Error.ShouldBe("Escriba el nombre del proveedor.");
    }

    [Fact]
    public async Task Registrar_ProductoQueNoExiste_Falla()
    {
        var resultado = await _servicio.RegistrarAsync(Compra(lineas: new LineaNueva(Guid.CreateVersion7(), 1, 1_000m)), Cancelacion);

        resultado.Error.ShouldBe("Uno de los productos de la compra ya no existe.");
        _repositorio.Compras.ShouldBeEmpty();
    }

    [Fact]
    public async Task Registrar_ConErrorDeDominio_NoGuarda()
    {
        _producto = _repositorio.AgregarProducto(costo: 14_900m);

        var resultado = await _servicio.RegistrarAsync(Compra(lineas: new LineaNueva(_producto, 0, 1_000m)), Cancelacion);

        resultado.Error!.ShouldContain("cantidad");
        _repositorio.Compras.ShouldBeEmpty();
    }

    [Fact]
    public async Task Anular_DevuelveElStock()
    {
        _producto = _repositorio.AgregarProducto(costo: 14_900m);
        await _servicio.RegistrarAsync(Compra(), Cancelacion);

        var resultado = await _servicio.AnularAsync(_repositorio.Compras.Single().Id, "Se registró dos veces", Cancelacion);

        resultado.EsExitoso.ShouldBeTrue();
        _repositorio.Productos[_producto].StockActual.ShouldBe(0);
        _repositorio.Compras[0].Anulada.ShouldBeTrue();
        _repositorio.Movimientos.Last().Tipo.ShouldBe(TipoMovimiento.ReversionAnulacionCompra);
    }

    [Fact]
    public async Task Anular_ConOtraIgualVigente_ConservaElCostoDeLaQueQueda()
    {
        _producto = _repositorio.AgregarProducto(costo: 30_000m);
        var repetida = new LineaNueva(_producto, 10, 42_000m);
        await _servicio.RegistrarAsync(Compra(lineas: repetida), Cancelacion);
        await _servicio.RegistrarAsync(Compra(lineas: repetida), Cancelacion);
        await _servicio.RegistrarAsync(Compra(lineas: repetida), Cancelacion);

        await _servicio.AnularAsync(_repositorio.Compras[2].Id, "Repetida", Cancelacion);
        await _servicio.AnularAsync(_repositorio.Compras[0].Id, "Repetida", Cancelacion);

        _repositorio.Productos[_producto].StockActual.ShouldBe(10);
        _repositorio.Productos[_producto].Costo.ShouldBe(Money.De(42_000m));
    }

    [Fact]
    public async Task Anular_CompraInexistente_Falla()
    {
        (await _servicio.AnularAsync(Guid.CreateVersion7(), "x", Cancelacion)).Error.ShouldBe("La compra no existe.");
    }

    private sealed class ComprasEnMemoria : ICompraRepository
    {
        private readonly List<Proveedor> _proveedores = [];

        public Dictionary<Guid, Producto> Productos { get; } = [];

        public List<Compra> Compras { get; } = [];

        public List<MovimientoInventario> Movimientos { get; } = [];

        public Guid AgregarProducto(decimal costo)
        {
            var producto = Producto.Crear(
                new DatosDeProducto(null, "Libreta", null, Money.De(costo), Money.De(costo * 2), null),
                DateTime.Now).Valor;
            Productos[producto.Id] = producto;
            return producto.Id;
        }

        public Task<IReadOnlyList<OpcionDeLista>> ListarProveedoresAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<OpcionDeLista>>([.. _proveedores.Select(p => new OpcionDeLista(p.Id, p.Nombre))]);

        public Task<Proveedor?> BuscarProveedorAsync(string nombreBusqueda, CancellationToken cancellationToken) =>
            Task.FromResult(_proveedores.FirstOrDefault(p => p.NombreBusqueda == nombreBusqueda));

        public Task<IReadOnlyDictionary<Guid, Producto>> ObtenerProductosAsync(
            IEnumerable<Guid> ids, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<Guid, Producto>>(
                ids.Where(Productos.ContainsKey).ToDictionary(id => id, id => Productos[id]));

        public Task<IReadOnlyDictionary<Guid, Producto>> ObtenerProductosPorPresentacionAsync(
            IEnumerable<Guid> presentacionIds, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<Guid, Producto>>(presentacionIds.Distinct().ToDictionary(
                id => id, id => Productos.Values.Single(p => p.Presentaciones.Any(x => x.Id == id))));

        public Task RegistrarAsync(
            Compra compra, IReadOnlyCollection<Producto> productos, IReadOnlyList<MovimientoInventario> movimientos,
            CancellationToken cancellationToken)
        {
            if (!_proveedores.Contains(compra.Proveedor))
            {
                _proveedores.Add(compra.Proveedor);
            }

            compra.AsignarNumero(Compras.Count == 0 ? 1 : Compras.Max(c => c.Numero) + 1);
            Compras.Add(compra);
            Movimientos.AddRange(movimientos);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<CompraResumen>> BuscarAsync(FiltroCompras filtro, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> HayComprasAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<CompraDetalle?> ObtenerDetalleAsync(Guid id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Compra?> ObtenerAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Compras.FirstOrDefault(c => c.Id == id));

        public Task<IReadOnlySet<Guid>> ObtenerPresentacionesConCambioPosteriorAsync(
            Compra compra, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlySet<Guid>>(Compras
                .Where(c => c.Numero > compra.Numero ? !c.Anulada : c.FechaAnulacion >= compra.FechaRegistro)
                .SelectMany(c => c.Lineas)
                .Select(l => l.PresentacionId)
                .ToHashSet());

        public Task AnularAsync(
            Compra compra, IReadOnlyCollection<Producto> productos, IReadOnlyList<MovimientoInventario> movimientos,
            CancellationToken cancellationToken)
        {
            Movimientos.AddRange(movimientos);
            return Task.CompletedTask;
        }
    }
}
