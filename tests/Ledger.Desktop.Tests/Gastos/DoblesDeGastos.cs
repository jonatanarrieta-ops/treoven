using Ledger.Application.Gastos;
using Ledger.Application.Productos;
using Ledger.Desktop.Gastos;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Tests.Ventas.Lista;
using Ledger.Domain.Common;
using Ledger.Domain.Gastos;

namespace Ledger.Desktop.Tests.Gastos;

// Los gastos de la maqueta, en diciembre de 2026, y los fijos de noviembre.
internal sealed class GastosFalsos : IServicioDeGastos
{
    public static readonly GastoResumen Arriendo = Fijo("Arriendo", 1, 895_000m, "Inmobiliaria Centro");
    public static readonly GastoResumen Internet = Fijo("Internet", 5, 85_000m);
    public static readonly GastoResumen Bolsas = Variable("Bolsas", 7, 25_000m, "Empaques Rueda");
    public static readonly GastoResumen Publicidad = Variable("Publicidad", 12, 60_000m);
    public static readonly FijoQueFalta Agua = new("Agua", new DateOnly(2026, 12, 14), 62_000m, "Acueducto", "Contrato 88");

    private readonly List<(TaskCompletionSource<ResultadoDeGastos> Respuesta, ResultadoDeGastos Resultado)> _pendientes = [];

    public List<GastoResumen> Gastos { get; } =
    [
        Publicidad, Bolsas, Internet, Arriendo,
        Fijo("Arriendo", 1, 895_000m) with { Fecha = new DateOnly(2026, 11, 1) },
        Variable("Bolsas", 9, 20_000m) with { Fecha = new DateOnly(2026, 11, 9) },
        Fijo("Arriendo", 1, 880_000m) with { Fecha = new DateOnly(2026, 10, 1) },
    ];

    public List<FijoQueFalta> Faltan { get; } = [Agua];

    public List<FiltroGastos> Filtros { get; } = [];

    public List<GastoEditado> Creados { get; } = [];

    public List<(Guid Id, GastoEditado Datos)> Editados { get; } = [];

    public List<Guid> Eliminados { get; } = [];

    public string? Error { get; set; }

    // Deja las búsquedas sin responder hasta llamar a Responder, para cruzarlas.
    public bool Retener { get; set; }

    // Mientras no termine, lo que se guarda sigue a medias.
    public TaskCompletionSource? Guardando { get; set; }

    public static GastoResumen Fijo(string concepto, int dia, decimal valor, string? proveedor = null) =>
        new(Guid.CreateVersion7(), TipoGasto.Fijo, concepto, new DateOnly(2026, 12, dia), valor, proveedor, null, DeCaja: false,
            Registrado: new DateTime(2026, 12, dia, 9, 30, 0));

    public static GastoResumen Variable(string concepto, int dia, decimal valor, string? proveedor = null) =>
        Fijo(concepto, dia, valor, proveedor) with { Tipo = TipoGasto.Variable };

    public Task<ResultadoDeGastos> BuscarAsync(FiltroGastos filtro, CancellationToken cancellationToken = default)
    {
        Filtros.Add(filtro);
        List<GastoResumen> gastos =
        [
            .. Gastos.Where(g => !(g.Fecha < filtro.Desde) && !(g.Fecha > filtro.Hasta)
                && g.Concepto.Contains(filtro.Texto ?? string.Empty, StringComparison.OrdinalIgnoreCase)),
        ];
        var resultado = new ResultadoDeGastos(gastos, Sumar(gastos, TipoGasto.Fijo), Sumar(gastos, TipoGasto.Variable));
        if (!Retener)
        {
            return Task.FromResult(resultado);
        }

        _pendientes.Add((new TaskCompletionSource<ResultadoDeGastos>(), resultado));
        return _pendientes[^1].Respuesta.Task;
    }

    public void Responder(int pendiente) => _pendientes[pendiente].Respuesta.SetResult(_pendientes[pendiente].Resultado);

    public Task<IReadOnlyList<FijoQueFalta>> ListarFijosQueFaltanAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<FijoQueFalta>>([.. Faltan]);

    public Task<IReadOnlyList<string>> ListarConceptosAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<string>>([.. Gastos.Select(g => g.Concepto).Distinct().Order()]);

    public Task<IReadOnlyList<OpcionDeLista>> ListarProveedoresAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OpcionDeLista>>([new(Guid.CreateVersion7(), "Empaques Rueda")]);

    public async Task<Resultado<Guid>> CrearAsync(GastoEditado datos, CancellationToken cancellationToken = default)
    {
        Creados.Add(datos);
        await (Guardando?.Task ?? Task.CompletedTask);
        if (Error is not null)
        {
            return Resultado.Fallo<Guid>(Error);
        }

        var gasto = De(Guid.CreateVersion7(), datos, new DateTime(2026, 12, 15, 10, 0, 0));
        Gastos.Insert(0, gasto);
        Faltan.RemoveAll(f => f.Concepto == gasto.Concepto);
        return Resultado.Exito(gasto.Id);
    }

    public Task<Resultado> EditarAsync(Guid id, GastoEditado datos, CancellationToken cancellationToken = default)
    {
        Editados.Add((id, datos));
        if (Error is not null)
        {
            return Task.FromResult(Resultado.Fallo(Error));
        }

        int lugar = Gastos.FindIndex(g => g.Id == id);
        Gastos[lugar] = De(id, datos, Gastos[lugar].Registrado);
        return Task.FromResult(Resultado.Exito());
    }

    public Task<Resultado> EliminarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (Error is not null)
        {
            return Task.FromResult(Resultado.Fallo(Error));
        }

        Eliminados.Add(id);
        Gastos.RemoveAll(g => g.Id == id);
        return Task.FromResult(Resultado.Exito());
    }

    private static GastoResumen De(Guid id, GastoEditado datos, DateTime registrado) =>
        new(id, datos.Tipo, datos.Concepto!, datos.Fecha, datos.Valor, datos.Proveedor, datos.Nota, datos.DeCaja, registrado);

    private static decimal Sumar(List<GastoResumen> gastos, TipoGasto tipo) => gastos.Where(g => g.Tipo == tipo).Sum(g => g.Valor);
}

// El 15 de diciembre de 2026, con un cronómetro que avanza a mano. Las esperas se cumplen enseguida.
internal sealed class RelojDeGastos() : RelojFijo(new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(-5)))
{
    public TimeSpan Pasado { get; set; }

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => Pasado.Ticks;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        callback(state);
        return new Cumplida();
    }

    private sealed class Cumplida : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period) => false;

        public void Dispose()
        {
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}

internal sealed class GastosDePrueba
{
    public GastosDePrueba()
    {
        Formulario = new FormularioDeGastoViewModel(Servicio, Dialogos, Reloj);
        ViewModel = new GastosViewModel(Servicio, Formulario, PorRegistrar, Reloj);
    }

    public GastosFalsos Servicio { get; } = new();

    public DialogosFalsos Dialogos { get; } = new();

    public RelojDeGastos Reloj { get; } = new();

    public GastoPorRegistrar PorRegistrar { get; } = new();

    public FormularioDeGastoViewModel Formulario { get; }

    public GastosViewModel ViewModel { get; }
}
