using Ivranoq.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Ivranoq.Infrastructure.Persistencia.Repositorios;

// El Id lo asigna el dominio, así que EF no distingue por la clave lo nuevo de lo ya guardado y hay que preguntarle a la base.
internal static class Seguimiento
{
    public static async Task AgregarOActualizarAsync<T>(
        this IvranoqDbContext contexto, T entidad, CancellationToken cancellationToken)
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

    // Va después de un Update, que marca todo como modificado, y pasa a insertar lo que aún no está en la base.
    public static async Task InsertarLasNuevasAsync<T>(
        this IvranoqDbContext contexto, IReadOnlyCollection<T> entidades, CancellationToken cancellationToken)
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
