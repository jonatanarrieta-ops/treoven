using Ivranoq.Application.Configuracion;
using Ivranoq.Domain.Common;

namespace Ivranoq.Desktop.Tests.Dobles;

internal sealed class ListasFalsas : IServicioDeListas
{
    private readonly Guid _efectivo = Guid.CreateVersion7();
    private readonly Guid _transferencia = Guid.CreateVersion7();

    public TipoDeLista? UltimoTipo { get; private set; }

    public List<string> Creados { get; } = [];

    public List<bool> MarcasAlCrear { get; } = [];

    public List<(TipoDeLista Tipo, Guid Id, bool Marcado)> MarcasCambiadas { get; } = [];

    public List<(TipoDeLista Tipo, Guid Id)> Subidos { get; } = [];

    public List<(TipoDeLista Tipo, Guid Id)> Bajados { get; } = [];

    public int Lecturas { get; private set; }

    public string? ErrorAlCambiarActivo { get; set; }

    public Task Espera { get; set; } = Task.CompletedTask;

    public async Task<IReadOnlyList<ElementoDeLista>> ListarAsync(TipoDeLista tipo, CancellationToken cancellationToken = default)
    {
        UltimoTipo = tipo;
        Lecturas++;
        await Espera;
        return [new(_efectivo, "Efectivo", true, true, 1, 5), new(_transferencia, "Transferencia", true, false, 2, 0)];
    }

    public Task<Resultado> CrearAsync(TipoDeLista tipo, string? nombre, bool marcado, CancellationToken cancellationToken = default)
    {
        if (nombre == "Efectivo")
        {
            return Task.FromResult(Resultado.Fallo("Ya existe \"Efectivo\"."));
        }

        Creados.Add(nombre!);
        MarcasAlCrear.Add(marcado);
        return Task.FromResult(Resultado.Exito());
    }

    public Task<Resultado> RenombrarAsync(TipoDeLista tipo, Guid id, string? nombre, CancellationToken cancellationToken = default) =>
        Task.FromResult(Resultado.Exito());

    public Task<Resultado> CambiarActivoAsync(TipoDeLista tipo, Guid id, bool activo, CancellationToken cancellationToken = default) =>
        Task.FromResult(ErrorAlCambiarActivo is null ? Resultado.Exito() : Resultado.Fallo(ErrorAlCambiarActivo));

    public Task<Resultado> CambiarMarcaAsync(TipoDeLista tipo, Guid id, bool marcado, CancellationToken cancellationToken = default)
    {
        MarcasCambiadas.Add((tipo, id, marcado));
        return Task.FromResult(Resultado.Exito());
    }

    public Task<Resultado> SubirAsync(TipoDeLista tipo, Guid id, CancellationToken cancellationToken = default)
    {
        Subidos.Add((tipo, id));
        return Task.FromResult(Resultado.Exito());
    }

    public Task<Resultado> BajarAsync(TipoDeLista tipo, Guid id, CancellationToken cancellationToken = default)
    {
        Bajados.Add((tipo, id));
        return Task.FromResult(Resultado.Exito());
    }

    public Task<Resultado> EliminarAsync(TipoDeLista tipo, Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Resultado.Exito());
}
