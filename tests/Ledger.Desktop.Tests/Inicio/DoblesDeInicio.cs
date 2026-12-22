using Ledger.Application.Balance;
using Ledger.Application.Inicio;

namespace Ledger.Desktop.Tests.Inicio;

internal sealed class InicioFalso : IServicioDeInicio
{
    public static readonly DateOnly Hoy = new(2026, 12, 19);

    private readonly List<(TaskCompletionSource<ResumenDeInicio> Tarea, ResumenDeInicio Resumen)> _pendientes = [];

    public ResumenDeInicio Resumen { get; set; } = new(
        Hoy, 1_284_000m, 14, 9_870_000m, 6_950_000m, 6_435_000m, 940_000m, 6, 2,
        Dias(400, 550, 350, 620, 700, 900, 300, 480, 520, 440, 660, 740, 950, 580),
        [
            Producto("Pantalón cargo", 0, 3), Producto("Gorra plana", 1, 4), Producto("Sandalia cuero", 2, 5),
            Producto("Jean slim negro", 3, 6), Producto("Gafas aviador", 2, 4), Producto("Zapato casual", 3, 5),
        ],
        HayVentas: true);

    // Deja las lecturas sin responder hasta llamar a Responder, para cruzarlas.
    public bool Retener { get; set; }

    public static ProductoPorReponer Producto(string nombre, int stock, int? minimo, string? imagen = null) =>
        new(Guid.CreateVersion7(), nombre, imagen, stock, minimo);

    // El último monto es el de hoy.
    public static IReadOnlyList<VentasDelDia> Dias(params int[] miles) =>
        [.. miles.Select((m, i) => new VentasDelDia(Hoy.AddDays(i - miles.Length + 1), m * 1_000m))];

    public Task<ResumenDeInicio> ObtenerAsync(CancellationToken cancellationToken = default)
    {
        if (!Retener)
        {
            return Task.FromResult(Resumen);
        }

        var pendiente = new TaskCompletionSource<ResumenDeInicio>();
        _pendientes.Add((pendiente, Resumen));
        return pendiente.Task;
    }

    public void Responder(int lectura) => _pendientes[lectura].Tarea.SetResult(_pendientes[lectura].Resumen);
}
