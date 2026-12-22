using Ledger.Application.Ventas;
using Ledger.Desktop.Shell;
using Ledger.Desktop.Tests.Ventas.Lista;
using Ledger.Domain.Common;
using Ledger.Domain.Ventas;
using static Ledger.Desktop.Tests.Ventas.Clientes.DatosDeClientes;

namespace Ledger.Desktop.Tests.Ventas.Clientes;

internal static class DatosDeClientes
{
    public static readonly DateTimeOffset Ahora = new(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(-5));
    public static readonly DateOnly Hoy = new(2026, 12, 15);
    public static readonly Guid Laura = Guid.CreateVersion7();
    public static readonly Guid Carolina = Guid.CreateVersion7();
    public static readonly Guid Marta = Guid.CreateVersion7();
    public static readonly Guid VentaDeLaura = Guid.CreateVersion7();

    public static ClienteConSaldo Cliente(Guid id, string nombre, DeudaDeCliente? deuda = null, int compras = 2) => new(
        id, nombre, "300", new DateTime(2026, 11, 1), compras, 120_000m, compras == 0 ? null : new DateTime(2026, 12, 2), deuda);

    public static DeudaDeCliente Deuda(decimal saldo, decimal total = 80_000m, int dias = 3) => new(saldo, total, dias, null, null);

    public static VentaResumen Compra(Guid id, int numero, decimal bruto = 80_000m) => new(
        id, numero, new DateTime(2026, 12, 2), "Laura", "Tienda física", CondicionDePago.Credito, "Libreta", bruto, 0m, 70_000m, false, []);
}

internal sealed class ClientesFalsos : IServicioDeClientes
{
    private readonly List<(TaskCompletionSource Respuesta, FiltroClientes Filtro)> _pendientes = [];

    // Los que deben van primero, como los entrega la consulta.
    public List<ClienteConSaldo> Todos { get; } = [Cliente(Laura, "Laura", Deuda(70_000m)), Cliente(Carolina, "Carolina")];

    public int Vencidos { get; set; }

    // La primera mitad debe.
    public void Llenar(int cuantos)
    {
        Todos.Clear();
        Todos.AddRange(Enumerable.Range(0, cuantos).Select(i => Cliente(
            Guid.CreateVersion7(), i % 2 == 0 ? $"Ana {i}" : $"Un cliente con un nombre tan largo que no cabe en su tarjeta {i}",
            i < cuantos / 2 ? Deuda(1_250_000m, 2_000_000m) : null)));
    }

    public FiltroClientes? UltimoFiltro { get; private set; }

    public int Busquedas { get; private set; }

    public (string?, string?)? Creado { get; private set; }

    public (Guid, string?, string?)? Editado { get; private set; }

    public Guid? Eliminado { get; private set; }

    // Crear, editar y eliminar.
    public int Llamadas { get; private set; }

    public string? Error { get; set; }

    // Sin él, el servicio responde al instante.
    public TaskCompletionSource? Pendiente { get; set; }

    // Deja las búsquedas sin responder hasta llamar a Responder, para cruzarlas.
    public bool Retener { get; set; }

    public int LecturasQueFallan { get; set; }

    public async Task<ResultadoDeClientes> BuscarAsync(FiltroClientes filtro, CancellationToken cancellationToken = default)
    {
        UltimoFiltro = filtro;
        Busquedas++;
        if (LecturasQueFallan > 0)
        {
            LecturasQueFallan--;
            throw new InvalidOperationException("No se pudo leer la lista.");
        }

        if (Retener)
        {
            var respuesta = new TaskCompletionSource();
            _pendientes.Add((respuesta, filtro));
            await respuesta.Task;
        }

        var deudas = Todos.Select(c => c.Deuda).OfType<DeudaDeCliente>().ToList();
        return new ResultadoDeClientes(
            [
                .. Todos.Where(c => !filtro.SoloQueDeben || c.Deuda is not null)
                    .Where(c => c.Nombre.Contains(filtro.Texto ?? string.Empty, StringComparison.OrdinalIgnoreCase)),
            ],
            deudas.Sum(d => d.Saldo), deudas.Count, Vencidos);
    }

    public void Responder(int busqueda) => _pendientes[busqueda].Respuesta.SetResult();

    public async Task<Resultado<Guid>> CrearAsync(string? nombre, string? contacto, CancellationToken cancellationToken = default)
    {
        Creado = (nombre, contacto);
        await EsperarAsync();
        if (Error is not null)
        {
            return Resultado.Fallo<Guid>(Error);
        }

        Todos.Add(Cliente(Marta, nombre!, compras: 0) with { Contacto = contacto });
        return Resultado.Exito(Marta);
    }

    public async Task<Resultado> EditarAsync(Guid id, string? nombre, string? contacto, CancellationToken cancellationToken = default)
    {
        Editado = (id, nombre, contacto);
        await EsperarAsync();
        if (Error is not null)
        {
            return Resultado.Fallo(Error);
        }

        int lugar = Todos.FindIndex(c => c.Id == id);
        Todos[lugar] = Todos[lugar] with { Nombre = nombre!.Trim(), Contacto = contacto };
        return Resultado.Exito();
    }

    public async Task<Resultado> EliminarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Eliminado = id;
        await EsperarAsync();
        if (Error is not null)
        {
            return Resultado.Fallo(Error);
        }

        Todos.RemoveAll(c => c.Id == id);
        return Resultado.Exito();
    }

    private Task EsperarAsync()
    {
        Llamadas++;
        return Pendiente?.Task ?? Task.CompletedTask;
    }
}

internal sealed class HistorialFalso : IServicioDeConsultaDeVentas
{
    private readonly List<TaskCompletionSource> _pendientes = [];

    public FiltroVentas? UltimoFiltro { get; private set; }

    public bool Retener { get; set; }

    public int LecturasQueFallan { get; set; }

    // El número de la venta dice de quién es: 9 es de Laura y 5 de los demás.
    public Func<Guid?, IReadOnlyList<VentaResumen>> Compras { get; set; } =
        cliente => [Compra(VentaDeLaura, cliente == Laura || cliente is null ? 9 : 5)];

    public async Task<ResultadoDeVentas> BuscarAsync(FiltroVentas filtro, CancellationToken cancellationToken = default)
    {
        UltimoFiltro = filtro;
        if (LecturasQueFallan > 0)
        {
            LecturasQueFallan--;
            throw new InvalidOperationException("No se pudo leer el historial.");
        }

        if (Retener)
        {
            var respuesta = new TaskCompletionSource();
            _pendientes.Add(respuesta);
            await respuesta.Task;
        }

        return new ResultadoDeVentas(Compras(filtro.ClienteId), 80_000m, 70_000m, 1);
    }

    public Task<bool> HayVentasAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public void Responder(int lectura) => _pendientes[lectura].SetResult();

    public Task<VentaDetalle?> ObtenerDetalleAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult<VentaDetalle?>(null);
}

internal sealed class NavegadorFalso : INavegador
{
    public Type? Pagina { get; private set; }

    public void IrA(Type pagina) => Pagina = pagina;
}

// Las pausas terminan cuando la prueba lo pide, no con el tiempo.
internal sealed class RelojConPausas(DateTimeOffset ahora) : RelojFijo(ahora)
{
    private readonly List<Action> _pausas = [];

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        _pausas.Add(() => callback(state));
        return new Pausa();
    }

    // Devuelve cuántas había.
    public int TerminarPausas()
    {
        Action[] pausas = [.. _pausas];
        _pausas.Clear();
        foreach (var terminar in pausas)
        {
            terminar();
        }

        return pausas.Length;
    }

    private sealed class Pausa : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period) => true;

        public void Dispose()
        {
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}

// Una lectura que falla al refrescar la lista no la espera nadie: en el programa la recoge el manejador general.
internal sealed class ErroresSueltos : SynchronizationContext
{
    public List<Exception> Errores { get; } = [];

    public override void Post(SendOrPostCallback d, object? state)
    {
        ArgumentNullException.ThrowIfNull(d);
        try
        {
            d(state);
        }
        catch (Exception ex)
        {
            Errores.Add(ex);
        }
    }
}
