using Ledger.Domain.Common;
using Ledger.Domain.Configuracion;

namespace Ledger.Application.Configuracion;

public enum EstadoDelAsistente
{
    SinEmpezar = 1,
    PorPersonalizar = 2,
    Completado = 3,
}

public interface IAsistenteRepository
{
    // Un solo SaveChanges: o queda todo o no queda nada.
    Task TerminarAsync(
        ConfiguracionNegocio configuracion, IReadOnlyList<Categoria> nuevas, CancellationToken cancellationToken);
}

public interface IServicioDeAsistente
{
    Task<EstadoDelAsistente> ObtenerEstadoAsync(CancellationToken cancellationToken = default);

    Task<Resultado> TerminarAsync(TipoDeTienda tipo, DatosDelRecibo recibo, CancellationToken cancellationToken = default);
}

public sealed class ServicioDeAsistente(
    IConfiguracionNegocioRepository configuraciones, IListasRepository listas, IAsistenteRepository asistente)
    : IServicioDeAsistente
{
    public async Task<EstadoDelAsistente> ObtenerEstadoAsync(CancellationToken cancellationToken = default)
    {
        // La configuración se crea junto con el acceso: si no existe, el primer uso no ha empezado.
        var configuracion = await configuraciones.ObtenerAsync(cancellationToken);
        return configuracion switch
        {
            null => EstadoDelAsistente.SinEmpezar,
            { AsistenteCompletado: false } => EstadoDelAsistente.PorPersonalizar,
            _ => EstadoDelAsistente.Completado,
        };
    }

    public async Task<Resultado> TerminarAsync(
        TipoDeTienda tipo, DatosDelRecibo recibo, CancellationToken cancellationToken = default)
    {
        var configuracion = await configuraciones.ObtenerAsync(cancellationToken)
            ?? throw new InvalidOperationException("La configuración no existe: falta el primer uso.");
        if (configuracion.AsistenteCompletado)
        {
            return Resultado.Fallo("El asistente ya se completó.");
        }

        var actualizacion = configuracion.ActualizarDatos(configuracion.NombreNegocio, recibo);
        if (!actualizacion.EsExitoso)
        {
            return actualizacion;
        }

        configuracion.CompletarAsistente();
        await asistente.TerminarAsync(
            configuracion, await CategoriasQueFaltanAsync(tipo, cancellationToken), cancellationToken);
        return Resultado.Exito();
    }

    private async Task<IReadOnlyList<Categoria>> CategoriasQueFaltanAsync(
        TipoDeTienda tipo, CancellationToken cancellationToken)
    {
        var actuales = await listas.ListarAsync(TipoDeLista.Categorias, cancellationToken);

        // Las desactivadas también cuentan: el nombre no se puede repetir.
        var yaEstan = actuales.Select(c => TextoDeBusqueda.Normalizar(c.Nombre)).ToHashSet();
        int orden = actuales.Count == 0 ? 0 : actuales.Max(c => c.Orden);
        return
        [
            .. CategoriasIniciales.De(tipo)
                .Where(nombre => !yaEstan.Contains(TextoDeBusqueda.Normalizar(nombre)))
                .Select(nombre => new Categoria(nombre, ++orden)),
        ];
    }
}
