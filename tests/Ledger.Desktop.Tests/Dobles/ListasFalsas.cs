using Ledger.Application.Configuracion;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Tests.Dobles;

internal sealed class ListasFalsas : IServicioDeListas
{
    private readonly Guid _efectivo = Guid.CreateVersion7();
    private readonly Guid _transferencia = Guid.CreateVersion7();

    public TipoDeLista? UltimoTipo { get; private set; }

    public List<string> Creados { get; } = [];

    public int Lecturas { get; private set; }

    public string? ErrorAlCambiarActivo { get; set; }

    // Lo que tarda en responder la lista; con una tarea fallida, no se puede leer.
    public Task Espera { get; set; } = Task.CompletedTask;

    public async Task<IReadOnlyList<ElementoDeLista>> ListarAsync(TipoDeLista tipo, CancellationToken cancellationToken = default)
    {
        UltimoTipo = tipo;
        Lecturas++;
        await Espera;
        return [new(_efectivo, "Efectivo", true, false, 1, 5), new(_transferencia, "Transferencia", true, false, 2, 0)];
    }

    public Task<Resultado> CrearAsync(TipoDeLista tipo, string? nombre, bool esVirtual, CancellationToken cancellationToken = default)
    {
        if (nombre == "Efectivo")
        {
            return Task.FromResult(Resultado.Fallo("Ya existe \"Efectivo\"."));
        }

        Creados.Add(nombre!);
        return Task.FromResult(Resultado.Exito());
    }

    public Task<Resultado> RenombrarAsync(TipoDeLista tipo, Guid id, string? nombre, CancellationToken cancellationToken = default) =>
        Task.FromResult(Resultado.Exito());

    public Task<Resultado> CambiarActivoAsync(TipoDeLista tipo, Guid id, bool activo, CancellationToken cancellationToken = default) =>
        Task.FromResult(ErrorAlCambiarActivo is null ? Resultado.Exito() : Resultado.Fallo(ErrorAlCambiarActivo));

    public Task<Resultado> CambiarVirtualAsync(Guid canalId, bool esVirtual, CancellationToken cancellationToken = default) =>
        Task.FromResult(Resultado.Exito());

    public Task<Resultado> MoverAsync(TipoDeLista tipo, Guid id, int direccion, CancellationToken cancellationToken = default) =>
        Task.FromResult(Resultado.Exito());

    public Task<Resultado> EliminarAsync(TipoDeLista tipo, Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Resultado.Exito());
}
