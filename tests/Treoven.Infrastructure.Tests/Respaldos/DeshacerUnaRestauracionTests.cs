using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Treoven.Application.Respaldos;
using Treoven.Application.Seguridad;
using Treoven.Domain.Common;
using Treoven.Domain.Configuracion;
using Treoven.Infrastructure.Almacenamiento;
using Treoven.Infrastructure.Persistencia;
using Treoven.Infrastructure.Persistencia.Repositorios;
using Treoven.Infrastructure.Respaldos;

namespace Treoven.Infrastructure.Tests.Respaldos;

public sealed class DeshacerUnaRestauracionTests : IAsyncLifetime
{
    private const string AntesDeRestaurar = "respaldo-antes-de-restaurar-2026-12-02_1530";

    private readonly RutasDeDatos _rutas =
        new(Path.Combine(Path.GetTempPath(), "Treoven.Pruebas", Guid.NewGuid().ToString("N")));

    private FabricaDeContextos _fabrica = null!;
    private ServicioDeRespaldos _servicio = null!;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _fabrica = new FabricaDeContextos(_rutas.ArchivoBaseDeDatos);
        var cambio = new CambioDeDatos(_rutas, NullLogger<CambioDeDatos>.Instance);
        var almacen = new AlmacenDeRespaldos(_rutas, _fabrica, cambio, NullLogger<AlmacenDeRespaldos>.Instance);
        await new InicializadorBaseDeDatos(_fabrica, _rutas, cambio, almacen, TimeProvider.System).InicializarAsync(Cancelacion);
        _servicio = new ServicioDeRespaldos(
            almacen, new AccesoAbierto(), new ConsultaDelUltimoRegistro(_fabrica), new RelojQuieto());
    }

    public ValueTask DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_rutas.CarpetaRaiz, recursive: true);
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task RestaurarDosVecesEnUnMinuto_ConservaLasDosCopias()
    {
        string viejo = (await _servicio.CrearManualAsync(_rutas.CarpetaRespaldos, Cancelacion)).Valor;
        await AgregarMetodoAsync("Venta de hoy");

        (await _servicio.RestaurarAsync(viejo, "clave", Cancelacion)).ShouldBe(FinDeLaRestauracion.Completa);
        (await TieneAsync("Venta de hoy")).ShouldBeFalse();
        string copia = Path.Combine(_rutas.CarpetaRespaldos, AntesDeRestaurar + ".zip");
        (await _servicio.RestaurarAsync(copia, "clave", Cancelacion)).ShouldBe(FinDeLaRestauracion.Completa);

        (await TieneAsync("Venta de hoy")).ShouldBeTrue();
        (await _servicio.ListarAsync(Cancelacion)).Where(r => r.Tipo == TipoDeRespaldo.AntesDeRestaurar)
            .Select(r => r.Nombre).ShouldBe([AntesDeRestaurar + ".zip", AntesDeRestaurar + "-2.zip"], ignoreOrder: true);
    }

    [Fact]
    public async Task DosManualesEnUnMinuto_QuedanLosDos()
    {
        await _servicio.CrearManualAsync(_rutas.CarpetaRespaldos, Cancelacion);
        var segundo = await _servicio.CrearManualAsync(_rutas.CarpetaRespaldos, Cancelacion);

        Path.GetFileName(segundo.Valor).ShouldBe("Treoven-respaldo-2026-12-02_1530-2.zip");
        (await _servicio.ListarAsync(Cancelacion)).Count(r => r.Tipo == TipoDeRespaldo.Manual).ShouldBe(2);
    }

    private async Task AgregarMetodoAsync(string nombre)
    {
        await using var contexto = _fabrica.CreateDbContext();
        contexto.MetodosPago.Add(new MetodoPago(nombre, 9, esEfectivo: false));
        await contexto.SaveChangesAsync(Cancelacion);
    }

    private async Task<bool> TieneAsync(string nombre)
    {
        await using var contexto = _fabrica.CreateDbContext();
        return await contexto.MetodosPago.AnyAsync(m => m.Nombre == nombre, Cancelacion);
    }

    private sealed class FabricaDeContextos(string archivo) : IDbContextFactory<TreovenDbContext>
    {
        public TreovenDbContext CreateDbContext() =>
            new(new DbContextOptionsBuilder<TreovenDbContext>().UseSqlite(ConexionSqlite.CadenaPara(archivo)).Options);
    }

    private sealed class RelojQuieto : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => new(2026, 12, 2, 15, 30, 0, TimeSpan.Zero);
    }

    private sealed class AccesoAbierto : IServicioDeAcceso
    {
        public Task<Resultado> IniciarSesionAsync(string? contrasena, CancellationToken cancellationToken = default) =>
            Task.FromResult(Resultado.Exito());

        public Task<Resultado<string>> ConfigurarPrimerUsoAsync(
            string? nombreNegocio, string? contrasena, string? confirmacion, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Resultado> CambiarContrasenaAsync(
            string? actual, string? nueva, string? confirmacion, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Resultado<string>> RecuperarAccesoAsync(
            string? codigo, string? nueva, string? confirmacion, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Resultado<string>> GenerarNuevoCodigoAsync(string? contrasena, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
