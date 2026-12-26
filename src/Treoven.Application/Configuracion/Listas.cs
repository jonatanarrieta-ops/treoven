using Treoven.Domain.Common;
using Treoven.Domain.Configuracion;

namespace Treoven.Application.Configuracion;

public enum TipoDeLista
{
    MetodosDePago = 1,
    CanalesDeVenta = 2,
    Categorias = 3,
}

// Marcado quiere decir "virtual" en un canal y "va al cajón" en un método de pago. Las categorías no llevan marca.
public sealed record ElementoDeLista(Guid Id, string Nombre, bool Activo, bool Marcado, int Orden, int Usos);

public interface IListasRepository
{
    Task<IReadOnlyList<ElementoDeLista>> ListarAsync(TipoDeLista tipo, CancellationToken cancellationToken);

    Task<ElementoDeCatalogo?> ObtenerAsync(TipoDeLista tipo, Guid id, CancellationToken cancellationToken);

    Task AgregarAsync(ElementoDeCatalogo elemento, CancellationToken cancellationToken);

    Task ActualizarAsync(IEnumerable<ElementoDeCatalogo> elementos, CancellationToken cancellationToken);

    Task EliminarAsync(ElementoDeCatalogo elemento, CancellationToken cancellationToken);
}

public interface IServicioDeListas
{
    Task<IReadOnlyList<ElementoDeLista>> ListarAsync(TipoDeLista tipo, CancellationToken cancellationToken = default);

    Task<Resultado> CrearAsync(TipoDeLista tipo, string? nombre, bool marcado, CancellationToken cancellationToken = default);

    Task<Resultado> RenombrarAsync(TipoDeLista tipo, Guid id, string? nombre, CancellationToken cancellationToken = default);

    Task<Resultado> CambiarActivoAsync(TipoDeLista tipo, Guid id, bool activo, CancellationToken cancellationToken = default);

    Task<Resultado> CambiarMarcaAsync(TipoDeLista tipo, Guid id, bool marcado, CancellationToken cancellationToken = default);

    Task<Resultado> SubirAsync(TipoDeLista tipo, Guid id, CancellationToken cancellationToken = default);

    Task<Resultado> BajarAsync(TipoDeLista tipo, Guid id, CancellationToken cancellationToken = default);

    Task<Resultado> EliminarAsync(TipoDeLista tipo, Guid id, CancellationToken cancellationToken = default);
}

public sealed class ServicioDeListas(IListasRepository repositorio) : IServicioDeListas
{
    private const string NoExiste = "Ese elemento ya no existe.";

    public Task<IReadOnlyList<ElementoDeLista>> ListarAsync(TipoDeLista tipo, CancellationToken cancellationToken = default) =>
        repositorio.ListarAsync(tipo, cancellationToken);

    public async Task<Resultado> CrearAsync(
        TipoDeLista tipo, string? nombre, bool marcado, CancellationToken cancellationToken = default)
    {
        var lista = await repositorio.ListarAsync(tipo, cancellationToken);
        var validacion = ValidarNombre(nombre, lista, exceptoId: null);
        if (!validacion.EsExitoso)
        {
            return validacion;
        }

        int orden = lista.Count == 0 ? 1 : lista.Max(e => e.Orden) + 1;
        ElementoDeCatalogo nuevo = tipo switch
        {
            TipoDeLista.MetodosDePago => new MetodoPago(nombre!, orden, marcado),
            TipoDeLista.CanalesDeVenta => new CanalVenta(nombre!, orden, marcado),
            _ => new Categoria(nombre!, orden),
        };
        await repositorio.AgregarAsync(nuevo, cancellationToken);
        return Resultado.Exito();
    }

    public async Task<Resultado> RenombrarAsync(
        TipoDeLista tipo, Guid id, string? nombre, CancellationToken cancellationToken = default)
    {
        var validacion = ValidarNombre(nombre, await repositorio.ListarAsync(tipo, cancellationToken), id);
        if (!validacion.EsExitoso)
        {
            return validacion;
        }

        var elemento = await repositorio.ObtenerAsync(tipo, id, cancellationToken);
        if (elemento is null)
        {
            return Resultado.Fallo(NoExiste);
        }

        elemento.Renombrar(nombre!);
        await repositorio.ActualizarAsync([elemento], cancellationToken);
        return Resultado.Exito();
    }

    public async Task<Resultado> CambiarActivoAsync(
        TipoDeLista tipo, Guid id, bool activo, CancellationToken cancellationToken = default)
    {
        var elemento = await repositorio.ObtenerAsync(tipo, id, cancellationToken);
        if (elemento is null)
        {
            return Resultado.Fallo(NoExiste);
        }

        if (!activo && tipo != TipoDeLista.Categorias)
        {
            var lista = await repositorio.ListarAsync(tipo, cancellationToken);
            if (!lista.Any(e => e.Activo && e.Id != id))
            {
                return Resultado.Fallo(tipo == TipoDeLista.MetodosDePago
                    ? "Debe quedar al menos un método de pago activo para poder vender."
                    : "Debe quedar al menos un canal de venta activo para poder vender.");
            }
        }

        if (activo)
        {
            elemento.Activar();
        }
        else
        {
            elemento.Desactivar();
        }

        await repositorio.ActualizarAsync([elemento], cancellationToken);
        return Resultado.Exito();
    }

    public async Task<Resultado> CambiarMarcaAsync(
        TipoDeLista tipo, Guid id, bool marcado, CancellationToken cancellationToken = default)
    {
        var elemento = await repositorio.ObtenerAsync(tipo, id, cancellationToken);
        switch (elemento)
        {
            case null:
                return Resultado.Fallo(NoExiste);
            case CanalVenta canal:
                canal.MarcarComoVirtual(marcado);
                break;
            case MetodoPago metodo:
                metodo.MarcarComoEfectivo(marcado);
                break;
            default:
                return Resultado.Fallo("Las categorías no llevan esa marca.");
        }

        await repositorio.ActualizarAsync([elemento], cancellationToken);
        return Resultado.Exito();
    }

    public Task<Resultado> SubirAsync(TipoDeLista tipo, Guid id, CancellationToken cancellationToken = default) =>
        MoverAsync(tipo, id, desplazamiento: -1, cancellationToken);

    public Task<Resultado> BajarAsync(TipoDeLista tipo, Guid id, CancellationToken cancellationToken = default) =>
        MoverAsync(tipo, id, desplazamiento: 1, cancellationToken);

    private async Task<Resultado> MoverAsync(TipoDeLista tipo, Guid id, int desplazamiento, CancellationToken cancellationToken)
    {
        var ordenados = (await repositorio.ListarAsync(tipo, cancellationToken)).OrderBy(e => e.Orden).ThenBy(e => e.Id).ToList();
        int posicion = ordenados.FindIndex(e => e.Id == id);
        int destino = posicion + desplazamiento;
        if (posicion < 0 || destino < 0 || destino >= ordenados.Count)
        {
            return Resultado.Exito();
        }

        (ordenados[posicion], ordenados[destino]) = (ordenados[destino], ordenados[posicion]);
        var cambiados = new List<ElementoDeCatalogo>();
        for (int i = 0; i < ordenados.Count; i++)
        {
            if (ordenados[i].Orden == i + 1)
            {
                continue;
            }

            var elemento = await repositorio.ObtenerAsync(tipo, ordenados[i].Id, cancellationToken);
            elemento?.CambiarOrden(i + 1);
            if (elemento is not null)
            {
                cambiados.Add(elemento);
            }
        }

        await repositorio.ActualizarAsync(cambiados, cancellationToken);
        return Resultado.Exito();
    }

    public async Task<Resultado> EliminarAsync(TipoDeLista tipo, Guid id, CancellationToken cancellationToken = default)
    {
        var lista = await repositorio.ListarAsync(tipo, cancellationToken);
        var resumen = lista.FirstOrDefault(e => e.Id == id);
        var elemento = await repositorio.ObtenerAsync(tipo, id, cancellationToken);
        if (resumen is null || elemento is null)
        {
            return Resultado.Fallo(NoExiste);
        }

        if (resumen.Usos > 0)
        {
            return Resultado.Fallo("Ya se usó, así que no se puede borrar. Desactívelo para que deje de aparecer.");
        }

        if (tipo != TipoDeLista.Categorias && !lista.Any(e => e.Activo && e.Id != id))
        {
            return Resultado.Fallo("Debe quedar al menos uno activo para poder vender.");
        }

        await repositorio.EliminarAsync(elemento, cancellationToken);
        return Resultado.Exito();
    }

    private static Resultado ValidarNombre(string? nombre, IReadOnlyList<ElementoDeLista> lista, Guid? exceptoId)
    {
        var validacion = ElementoDeCatalogo.ValidarNombre(nombre);
        if (!validacion.EsExitoso)
        {
            return validacion;
        }

        string buscado = TextoDeBusqueda.Normalizar(nombre);
        var repetido = lista.FirstOrDefault(e => e.Id != exceptoId && TextoDeBusqueda.Normalizar(e.Nombre) == buscado);
        return repetido switch
        {
            null => Resultado.Exito(),
            { Activo: true } => Resultado.Fallo($"Ya existe \"{repetido.Nombre}\"."),
            _ => Resultado.Fallo($"Ya existe \"{repetido.Nombre}\", pero está desactivado. Actívelo en lugar de crearlo otra vez."),
        };
    }
}
