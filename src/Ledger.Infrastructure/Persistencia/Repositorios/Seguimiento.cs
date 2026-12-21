using Ledger.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Persistencia.Repositorios;

// El Id lo asigna el dominio al crear la entidad, así que EF no distingue por la clave lo nuevo de lo ya guardado
// (Update marca todo como modificado). Se le pregunta a la base.
internal static class Seguimiento
{
    // Lo nuevo se inserta; lo existente se actualiza (por ejemplo, si cambió el contacto de un cliente).
    public static async Task AgregarOActualizarAsync<T>(
        this LedgerDbContext contexto, T entidad, CancellationToken cancellationToken)
        where T : Entidad
    {
        Guid id = entidad.Id;
        if (await contexto.Set<T>().AnyAsync(e => e.Id == id, cancellationToken))
        {
            contexto.Update(entidad);
        }
        else
        {
            contexto.Add(entidad);
        }
    }

    // Después de un Update: las entidades seguidas que aún no están en la base (un abono nuevo) se pasan a insertar.
    public static async Task InsertarLasNuevasAsync<T>(
        this LedgerDbContext contexto, IReadOnlyCollection<T> entidades, CancellationToken cancellationToken)
        where T : Entidad
    {
        var ids = entidades.Select(e => e.Id).ToList();
        var guardadas = await contexto.Set<T>()
            .Where(e => ids.Contains(e.Id))
            .Select(e => e.Id)
            .ToListAsync(cancellationToken);

        foreach (var entidad in entidades.Where(e => !guardadas.Contains(e.Id)))
        {
            contexto.Entry(entidad).State = EntityState.Added;
        }
    }
}
