using Ledger.Application.Compras;
using Ledger.Application.Productos;
using Ledger.Domain.Common;
using Ledger.Domain.Compras;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;

namespace Ledger.Application.Tests.Compras;

public sealed class ServicioDeComprasTests
{
    private static readonly DateOnly Hoy = new(2026, 12, 3);

    private readonly ComprasEnMemoria _repositorio = new();
    private readonly ServicioDeCompras _servicio;

    public ServicioDeComprasTests() => _servicio = new ServicioDeCompras(_repositorio, TimeProvider.System);

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    private static NuevaCompra Compra(string proveedor = "Temu", string? contacto = null, params LineaNueva[] lineas) =>
        new(proveedor, contacto, Hoy, null, 0m, lineas.Length > 0 ? lineas : [new LineaNueva(1, 6, 15_600m)]);

    [Fact]
    public async Task Registrar_ProveedorNuevo_LoCreaYSubeElStock()
    {
        _repositorio.AgregarProducto(1, costo: 14_900m);

        var resultado = await _servicio.RegistrarAsync(Compra(), Cancelacion);

        resultado.EsExitoso.ShouldBeTrue();
        var compra = _repositorio.Compras.Single();
        compra.Proveedor.Nombre.ShouldBe("Temu");
        _repositorio.Productos[1].StockActual.ShouldBe(6);
        _repositorio.Movimientos.Single().Tipo.ShouldBe(TipoMovimiento.EntradaCompra);
    }

    [Fact]
    public async Task Registrar_MismoProveedorEscritoDistinto_NoLoDuplica()
    {
        _repositorio.AgregarProducto(1, costo: 14_900m);
        await _servicio.RegistrarAsync(Compra("Temu"), Cancelacion);

        await _servicio.RegistrarAsync(Compra(" TEMU "), Cancelacion);

        _repositorio.Compras.Select(c => c.Proveedor).Distinct().Count().ShouldBe(1);
    }

    [Fact]
    public async Task Registrar_ProveedorExistenteConContactoNuevo_LoActualiza()
    {
        _repositorio.AgregarProducto(1, costo: 14_900m);
        await _servicio.RegistrarAsync(Compra("Distribuidora", null), Cancelacion);

        await _servicio.RegistrarAsync(Compra("distribuidora", "3001234567"), Cancelacion);

        _repositorio.Compras[0].Proveedor.Contacto.ShouldBe("3001234567");
    }

    [Fact]
    public async Task Registrar_SinProveedor_Falla()
    {
        _repositorio.AgregarProducto(1, costo: 14_900m);

        (await _servicio.RegistrarAsync(Compra(" "), Cancelacion)).Error.ShouldBe("Escriba el nombre del proveedor.");
    }

    [Fact]
    public async Task Registrar_ProductoQueNoExiste_Falla()
    {
        var resultado = await _servicio.RegistrarAsync(Compra(lineas: new LineaNueva(99, 1, 1_000m)), Cancelacion);

        resultado.Error.ShouldBe("Uno de los productos de la compra ya no existe.");
        _repositorio.Compras.ShouldBeEmpty();
    }

    [Fact]
    public async Task Registrar_ConErrorDeDominio_NoGuarda()
    {
        _repositorio.AgregarProducto(1, costo: 14_900m);

        var resultado = await _servicio.RegistrarAsync(Compra(lineas: new LineaNueva(1, 0, 1_000m)), Cancelacion);

        resultado.Error!.ShouldContain("cantidad");
        _repositorio.Compras.ShouldBeEmpty();
    }

    [Fact]
    public async Task Anular_DevuelveElStock()
    {
        _repositorio.AgregarProducto(1, costo: 14_900m);
        await _servicio.RegistrarAsync(Compra(), Cancelacion);

        var resultado = await _servicio.AnularAsync(1, "Se registró dos veces", Cancelacion);

        resultado.EsExitoso.ShouldBeTrue();
        _repositorio.Productos[1].StockActual.ShouldBe(0);
        _repositorio.Compras[0].Anulada.ShouldBeTrue();
        _repositorio.Movimientos.Last().Tipo.ShouldBe(TipoMovimiento.ReversionAnulacionCompra);
    }

    [Fact]
    public async Task Anular_CompraInexistente_Falla()
    {
        (await _servicio.AnularAsync(5, "x", Cancelacion)).Error.ShouldBe("La compra no existe.");
    }

    [Fact]
    public async Task Buscar_FechasAlReves_LasOrdena()
    {
        await _servicio.BuscarAsync(new FiltroCompras(new DateOnly(2026, 12, 31), new DateOnly(2026, 12, 1)), Cancelacion);

        _repositorio.UltimoFiltro!.Desde.ShouldBe(new DateOnly(2026, 12, 1));
        _repositorio.UltimoFiltro.Hasta.ShouldBe(new DateOnly(2026, 12, 31));
    }

    private sealed class ComprasEnMemoria : ICompraRepository
    {
        private readonly List<Proveedor> _proveedores = [];

        public Dictionary<int, Producto> Productos { get; } = [];

        public List<Compra> Compras { get; } = [];

        public List<MovimientoInventario> Movimientos { get; } = [];

        public FiltroCompras? UltimoFiltro { get; private set; }

        public void AgregarProducto(int id, decimal costo)
        {
            var producto = Producto.Crear(
                new DatosDeProducto(null, $"Producto {id}", null, Money.De(costo), Money.De(costo * 2), null),
                DateTime.Now).Valor;
            AsignarId(producto, id);
            Productos[id] = producto;
        }

        public Task<IReadOnlyList<OpcionDeLista>> ListarProveedoresAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<OpcionDeLista>>([.. _proveedores.Select(p => new OpcionDeLista(p.Id, p.Nombre))]);

        public Task<Proveedor?> BuscarProveedorAsync(string nombreBusqueda, CancellationToken cancellationToken) =>
            Task.FromResult(_proveedores.FirstOrDefault(p => p.NombreBusqueda == nombreBusqueda));

        public Task<IReadOnlyDictionary<int, Producto>> ObtenerProductosAsync(
            IEnumerable<int> ids, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<int, Producto>>(
                ids.Where(Productos.ContainsKey).ToDictionary(id => id, id => Productos[id]));

        public Task RegistrarAsync(
            Compra compra, IReadOnlyCollection<Producto> productos, IReadOnlyList<MovimientoInventario> movimientos,
            CancellationToken cancellationToken)
        {
            if (compra.Proveedor.Id == 0)
            {
                AsignarId(compra.Proveedor, _proveedores.Count + 1);
                _proveedores.Add(compra.Proveedor);
            }

            AsignarId(compra, Compras.Count + 1);
            Compras.Add(compra);
            Movimientos.AddRange(movimientos);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<CompraResumen>> BuscarAsync(FiltroCompras filtro, CancellationToken cancellationToken)
        {
            UltimoFiltro = filtro;
            return Task.FromResult<IReadOnlyList<CompraResumen>>([]);
        }

        public Task<CompraDetalle?> ObtenerDetalleAsync(int id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Compra?> ObtenerAsync(int id, CancellationToken cancellationToken) =>
            Task.FromResult(Compras.FirstOrDefault(c => c.Id == id));

        public Task AnularAsync(
            Compra compra, IReadOnlyCollection<Producto> productos, IReadOnlyList<MovimientoInventario> movimientos,
            CancellationToken cancellationToken)
        {
            Movimientos.AddRange(movimientos);
            return Task.CompletedTask;
        }

        private static void AsignarId(Entidad entidad, int id) =>
            typeof(Entidad).GetProperty(nameof(Entidad.Id))!.SetValue(entidad, id);
    }
}
