using Ledger.Application.Configuracion;
using Ledger.Domain.Common;
using Ledger.Domain.Configuracion;
using Ledger.Infrastructure.Persistencia.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Tests.Persistencia;

// Procesar la imagen demora: mientras tanto se puede guardar otro ajuste, o fallar el guardado.
public sealed class CambioDeLogoTests : IAsyncLifetime
{
    private readonly LogosConDemora _logos = new();
    private BaseDeDatosEnMemoria _baseDeDatos = null!;
    private ServicioDeConfiguracion _servicio = null!;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        _servicio = new ServicioDeConfiguracion(
            new ConfiguracionNegocioRepository(_baseDeDatos.ComoFabrica()), _logos);

        await using var contexto = _baseDeDatos.NuevoContexto();
        contexto.ConfiguracionesNegocio.Add(ConfiguracionNegocio.Crear("Mi Negocio").Valor);
        await contexto.SaveChangesAsync(Cancelacion);
    }

    public ValueTask DisposeAsync() => _baseDeDatos.DisposeAsync();

    [Fact]
    public async Task CambiarLogo_SiMientrasTantoCambiaLaPaleta_QuedanLosDos()
    {
        var cambio = _servicio.CambiarLogoAsync("logo.png", Cancelacion);
        await _servicio.CambiarPaletaAsync(Paleta.Bosque, Cancelacion);
        _logos.Terminar();

        (await cambio).EsExitoso.ShouldBeTrue();

        await using var contexto = _baseDeDatos.NuevoContexto();
        var guardada = await contexto.ConfiguracionesNegocio.SingleAsync(Cancelacion);
        guardada.Paleta.ShouldBe(Paleta.Bosque);
        guardada.Logo.ShouldBe(LogosConDemora.Nombre);
        _logos.Eliminados.ShouldBeEmpty();
    }

    [Fact]
    public async Task CambiarLogo_SinConfiguracion_NoDejaElArchivo()
    {
        await using (var contexto = _baseDeDatos.NuevoContexto())
        {
            await contexto.ConfiguracionesNegocio.ExecuteDeleteAsync(Cancelacion);
        }

        _logos.Terminar();

        await Should.ThrowAsync<InvalidOperationException>(() => _servicio.CambiarLogoAsync("logo.png", Cancelacion));

        _logos.Eliminados.ShouldBe([LogosConDemora.Nombre]);
    }

    [Fact]
    public async Task CambiarLogo_SiFallaElGuardado_NoDejaElArchivo()
    {
        await using (var contexto = _baseDeDatos.NuevoContexto())
        {
            await contexto.Database.ExecuteSqlRawAsync(
                "CREATE TRIGGER rechazar BEFORE UPDATE ON ConfiguracionNegocio BEGIN SELECT RAISE(ABORT, 'no'); END",
                Cancelacion);
        }

        _logos.Terminar();

        await Should.ThrowAsync<DbUpdateException>(() => _servicio.CambiarLogoAsync("logo.png", Cancelacion));

        _logos.Eliminados.ShouldBe([LogosConDemora.Nombre]);
    }

    // No termina de guardar la imagen hasta que la prueba lo diga.
    private sealed class LogosConDemora : IAlmacenDeLogo
    {
        public const string Nombre = "logo-nuevo.png";

        private readonly TaskCompletionSource _listo = new();

        public List<string> Eliminados { get; } = [];

        public void Terminar() => _listo.SetResult();

        public async Task<Resultado<string>> GuardarAsync(string rutaOrigen, CancellationToken cancellationToken)
        {
            await _listo.Task.WaitAsync(cancellationToken);
            return Resultado.Exito(Nombre);
        }

        public string Ruta(string nombre) => nombre;

        public void Eliminar(string nombre) => Eliminados.Add(nombre);
    }
}
