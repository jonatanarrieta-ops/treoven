using Treoven.Application.Ventas;
using Treoven.Domain.Common;
using Treoven.Domain.Inventario;
using Treoven.Domain.Productos;
using Treoven.Domain.Ventas;

namespace Treoven.Application.Tests.Dobles;

internal sealed class VentasEnMemoria : IVentaRepository
{
    public static readonly Guid TiendaFisica = Guid.CreateVersion7();
    public static readonly Guid Efectivo = Guid.CreateVersion7();
    public static readonly Guid Transferencia = Guid.CreateVersion7();

    private readonly List<Cliente> _clientes = [];

    public Dictionary<Guid, Producto> Productos { get; } = [];

    public List<Venta> Ventas { get; } = [];

    public List<MovimientoInventario> Movimientos { get; } = [];

    public List<MetodoPagoResumen> MetodosPago { get; } =
        [new(Efectivo, "Efectivo", EsEfectivo: true), new(Transferencia, "Transferencia", EsEfectivo: false)];

    public int Guardados { get; private set; }

    public Guid AgregarProducto(decimal costo, int stock)
    {
        var producto = Producto.Crear(
            new DatosDeProducto(null, "Libreta", null, Money.De(costo), Money.De(costo * 3), null),
            DateTime.Now).Valor;
        producto.RegistrarStockInicial(stock, DateTime.Now);
        Productos[producto.Id] = producto;
        return producto.Id;
    }

    public List<CanalResumen> Canales { get; } = [new(TiendaFisica, "Tienda física", false)];

    public Task<IReadOnlyList<CanalResumen>> ListarCanalesActivosAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CanalResumen>>([.. Canales]);

    public Task<IReadOnlyList<MetodoPagoResumen>> ListarMetodosPagoActivosAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<MetodoPagoResumen>>([.. MetodosPago]);

    public Task<IReadOnlyList<ClienteResumen>> ListarClientesAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ClienteResumen>>(
            [.. _clientes.Select(c => new ClienteResumen(c.Id, c.Nombre, c.Contacto))]);

    public Task<Cliente?> BuscarClienteAsync(string nombreBusqueda, CancellationToken cancellationToken) =>
        Task.FromResult(_clientes.FirstOrDefault(c => c.NombreBusqueda == nombreBusqueda));

    public Task<IReadOnlyDictionary<Guid, Producto>> ObtenerProductosAsync(
        IEnumerable<Guid> ids, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<Guid, Producto>>(
            ids.Where(Productos.ContainsKey).ToDictionary(id => id, id => Productos[id]));

    public Task<IReadOnlyDictionary<Guid, Producto>> ObtenerProductosPorPresentacionAsync(
        IEnumerable<Guid> presentacionIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<Guid, Producto>>(presentacionIds.Distinct().ToDictionary(
            id => id, id => Productos.Values.Single(p => p.Presentaciones.Any(x => x.Id == id))));

    public Task RegistrarAsync(
        Venta venta, IReadOnlyCollection<Producto> productos, IReadOnlyList<MovimientoInventario> movimientos,
        CancellationToken cancellationToken)
    {
        AgregarClienteNuevo(venta);
        venta.AsignarNumero(Ventas.Count == 0 ? 1 : Ventas.Max(v => v.Numero) + 1);
        Ventas.Add(venta);
        Movimientos.AddRange(movimientos);
        return Task.CompletedTask;
    }

    public Task<Venta?> ObtenerAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Ventas.FirstOrDefault(v => v.Id == id));

    public Task GuardarCambiosAsync(
        Venta venta, IReadOnlyCollection<Producto> productos, IReadOnlyList<MovimientoInventario> movimientos,
        CancellationToken cancellationToken)
    {
        Guardados++;
        AgregarClienteNuevo(venta);
        Movimientos.AddRange(movimientos);
        return Task.CompletedTask;
    }

    private void AgregarClienteNuevo(Venta venta)
    {
        if (venta.Cliente is { } cliente && !_clientes.Contains(cliente))
        {
            _clientes.Add(cliente);
        }
    }
}
