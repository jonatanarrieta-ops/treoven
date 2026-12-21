using Ledger.Application.Productos;
using Ledger.Application.Ventas;
using Ledger.Domain.Common;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;
using Ledger.Domain.Ventas;

namespace Ledger.Application.Tests.Dobles;

internal sealed class VentasEnMemoria : IVentaRepository
{
    public const int TiendaFisica = 1;
    public const int Efectivo = 1;
    public const int Transferencia = 2;

    private readonly List<Cliente> _clientes = [];

    public Dictionary<int, Producto> Productos { get; } = [];

    public List<Venta> Ventas { get; } = [];

    public List<MovimientoInventario> Movimientos { get; } = [];

    public int Guardados { get; private set; }

    public void AgregarProducto(int id, decimal costo, int stock)
    {
        var producto = Producto.Crear(
            new DatosDeProducto(null, $"Producto {id}", null, Money.De(costo), Money.De(costo * 3), null),
            DateTime.Now).Valor;
        AsignarId(producto, id);
        producto.RegistrarStockInicial(stock, DateTime.Now);
        Productos[id] = producto;
    }

    public Task<IReadOnlyList<CanalResumen>> ListarCanalesActivosAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CanalResumen>>([new CanalResumen(TiendaFisica, "Tienda física", false)]);

    public Task<IReadOnlyList<OpcionDeLista>> ListarMetodosPagoActivosAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<OpcionDeLista>>([new OpcionDeLista(Efectivo, "Efectivo"), new OpcionDeLista(Transferencia, "Transferencia")]);

    public Task<IReadOnlyList<ClienteResumen>> ListarClientesAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ClienteResumen>>(
            [.. _clientes.Select(c => new ClienteResumen(c.Id, c.Nombre, c.Contacto))]);

    public Task<Cliente?> BuscarClienteAsync(string nombreBusqueda, CancellationToken cancellationToken) =>
        Task.FromResult(_clientes.FirstOrDefault(c => c.NombreBusqueda == nombreBusqueda));

    public Task<IReadOnlyDictionary<int, Producto>> ObtenerProductosAsync(
        IEnumerable<int> ids, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<int, Producto>>(
            ids.Where(Productos.ContainsKey).ToDictionary(id => id, id => Productos[id]));

    public Task RegistrarAsync(
        Venta venta, IReadOnlyCollection<Producto> productos, IReadOnlyList<MovimientoInventario> movimientos,
        CancellationToken cancellationToken)
    {
        if (venta.Cliente is { Id: 0 } nuevo)
        {
            AsignarId(nuevo, _clientes.Count + 1);
            _clientes.Add(nuevo);
        }

        AsignarId(venta, Ventas.Count + 1);
        int pagoId = 1;
        foreach (var pago in venta.Pagos)
        {
            AsignarId(pago, pagoId++);
        }

        Ventas.Add(venta);
        Movimientos.AddRange(movimientos);
        return Task.CompletedTask;
    }

    public Task<Venta?> ObtenerAsync(int id, CancellationToken cancellationToken) =>
        Task.FromResult(Ventas.FirstOrDefault(v => v.Id == id));

    public Task GuardarCambiosAsync(
        Venta venta, IReadOnlyCollection<Producto> productos, IReadOnlyList<MovimientoInventario> movimientos,
        CancellationToken cancellationToken)
    {
        Guardados++;
        if (venta.Cliente is { Id: 0 } nuevo)
        {
            AsignarId(nuevo, _clientes.Count + 1);
            _clientes.Add(nuevo);
        }

        int siguiente = venta.Pagos.Count == 0 ? 1 : venta.Pagos.Max(p => p.Id) + 1;
        foreach (var pago in venta.Pagos.Where(p => p.Id == 0))
        {
            AsignarId(pago, siguiente++);
        }

        Movimientos.AddRange(movimientos);
        return Task.CompletedTask;
    }

    private static void AsignarId(Entidad entidad, int id) =>
        typeof(Entidad).GetProperty(nameof(Entidad.Id))!.SetValue(entidad, id);
}
