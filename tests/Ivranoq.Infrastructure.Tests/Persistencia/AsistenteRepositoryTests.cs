using Ivranoq.Domain.Configuracion;
using Ivranoq.Infrastructure.Persistencia.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace Ivranoq.Infrastructure.Tests.Persistencia;

public sealed class AsistenteRepositoryTests : IAsyncLifetime
{
    private BaseDeDatosEnMemoria _baseDeDatos = null!;
    private AsistenteRepository _repositorio = null!;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        _repositorio = new AsistenteRepository(_baseDeDatos.ComoFabrica());

        await using var contexto = _baseDeDatos.NuevoContexto();
        contexto.ConfiguracionesNegocio.Add(ConfiguracionNegocio.Crear("Mi Negocio").Valor);
        await contexto.SaveChangesAsync(Cancelacion);
    }

    public ValueTask DisposeAsync() => _baseDeDatos.DisposeAsync();

    [Fact]
    public async Task Terminar_GuardaLasCategoriasYMarcaElAsistente()
    {
        var configuracion = await ConfiguracionCompletadaAsync();

        await _repositorio.TerminarAsync(
            configuracion, [new Categoria("Tenis", 1), new Categoria("Botas", 2)], Cancelacion);

        await using var contexto = _baseDeDatos.NuevoContexto();
        (await contexto.ConfiguracionesNegocio.SingleAsync(Cancelacion)).AsistenteCompletado.ShouldBeTrue();
        (await contexto.Categorias.OrderBy(c => c.Orden).Select(c => c.Nombre).ToListAsync(Cancelacion))
            .ShouldBe(["Tenis", "Botas"]);
    }

    [Fact]
    public async Task Terminar_SiFallaLaConfiguracion_NoGuardaCategorias()
    {
        var configuracion = await ConfiguracionCompletadaAsync();

        // Sin la fila, la actualización de la configuración no afecta ninguna y el guardado falla.
        await using (var contexto = _baseDeDatos.NuevoContexto())
        {
            await contexto.ConfiguracionesNegocio.ExecuteDeleteAsync(Cancelacion);
        }

        await Should.ThrowAsync<DbUpdateConcurrencyException>(() => _repositorio.TerminarAsync(
            configuracion, [new Categoria("Tenis", 1), new Categoria("Botas", 2)], Cancelacion));

        await using var despues = _baseDeDatos.NuevoContexto();
        (await despues.Categorias.CountAsync(Cancelacion)).ShouldBe(0);
    }

    [Fact]
    public async Task Terminar_SiLaBaseRechazaUnaCategoria_NoGuardaNada()
    {
        await _baseDeDatos.CrearCategoriaAsync("Gorras");
        var configuracion = await ConfiguracionCompletadaAsync();

        // El nombre repetido solo lo rechaza el índice único, ya dentro del guardado.
        await Should.ThrowAsync<DbUpdateException>(() => _repositorio.TerminarAsync(
            configuracion, [new Categoria("Tenis", 2), new Categoria("gorras", 3)], Cancelacion));

        await ComprobarQueNoCambioAsync();
    }

    private async Task<ConfiguracionNegocio> ConfiguracionCompletadaAsync()
    {
        await using var contexto = _baseDeDatos.NuevoContexto();
        var configuracion = await contexto.ConfiguracionesNegocio.AsNoTracking().SingleAsync(Cancelacion);
        configuracion.CompletarAsistente();
        return configuracion;
    }

    private async Task ComprobarQueNoCambioAsync()
    {
        await using var contexto = _baseDeDatos.NuevoContexto();
        (await contexto.ConfiguracionesNegocio.SingleAsync(Cancelacion)).AsistenteCompletado.ShouldBeFalse();
        (await contexto.Categorias.Select(c => c.Nombre).ToListAsync(Cancelacion)).ShouldBe(["Gorras"]);
    }
}
