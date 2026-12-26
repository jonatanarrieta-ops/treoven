using Microsoft.EntityFrameworkCore;
using Treoven.Application.Configuracion;
using Treoven.Domain.Configuracion;
using Treoven.Domain.Productos;
using Treoven.Domain.Ventas;

namespace Treoven.Infrastructure.Persistencia.Repositorios;

public sealed class ListasRepository(IDbContextFactory<TreovenDbContext> fabrica) : IListasRepository
{
    public async Task<IReadOnlyList<ElementoDeLista>> ListarAsync(TipoDeLista tipo, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        var lista = tipo switch
        {
            TipoDeLista.MetodosDePago => await contexto.MetodosPago
                .Select(m => new ElementoDeLista(
                    m.Id, m.Nombre, m.Activo, m.EsEfectivo, m.Orden, contexto.Set<Pago>().Count(p => p.MetodoPagoId == m.Id)))
                .ToListAsync(cancellationToken),
            TipoDeLista.CanalesDeVenta => await contexto.CanalesVenta
                .Select(c => new ElementoDeLista(
                    c.Id, c.Nombre, c.Activo, c.EsVirtual, c.Orden, contexto.Ventas.Count(v => v.CanalVentaId == c.Id)))
                .ToListAsync(cancellationToken),
            _ => await contexto.Categorias
                .Select(c => new ElementoDeLista(
                    c.Id, c.Nombre, c.Activo, false, c.Orden, contexto.Set<Producto>().Count(p => p.CategoriaId == c.Id)))
                .ToListAsync(cancellationToken),
        };
        return [.. lista.OrderBy(e => e.Orden).ThenBy(e => e.Id)];
    }

    public async Task<ElementoDeCatalogo?> ObtenerAsync(TipoDeLista tipo, Guid id, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return tipo switch
        {
            TipoDeLista.MetodosDePago => await contexto.MetodosPago.AsNoTracking().SingleOrDefaultAsync(m => m.Id == id, cancellationToken),
            TipoDeLista.CanalesDeVenta => await contexto.CanalesVenta.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id, cancellationToken),
            _ => await contexto.Categorias.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id, cancellationToken),
        };
    }

    public async Task AgregarAsync(ElementoDeCatalogo elemento, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        contexto.Add(elemento);
        await contexto.SaveChangesAsync(cancellationToken);
    }

    public async Task ActualizarAsync(IEnumerable<ElementoDeCatalogo> elementos, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        contexto.UpdateRange(elementos);
        await contexto.SaveChangesAsync(cancellationToken);
    }

    public async Task EliminarAsync(ElementoDeCatalogo elemento, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        contexto.Remove(elemento);
        await contexto.SaveChangesAsync(cancellationToken);
    }
}
