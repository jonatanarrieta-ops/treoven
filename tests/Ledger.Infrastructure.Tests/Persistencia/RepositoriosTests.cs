using Ledger.Domain.Common;
using Ledger.Domain.Configuracion;
using Ledger.Domain.Seguridad;
using Ledger.Infrastructure.Persistencia.Repositorios;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Tests.Persistencia;

public sealed class RepositoriosTests : IAsyncLifetime
{
    private static readonly DateTime Fecha = new(2026, 12, 2, 9, 30, 0);

    private BaseDeDatosEnMemoria _baseDeDatos = null!;
    private AccesoRepository _accesos = null!;
    private ConfiguracionNegocioRepository _configuraciones = null!;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        var fabrica = _baseDeDatos.ComoFabrica();
        _accesos = new AccesoRepository(fabrica);
        _configuraciones = new ConfiguracionNegocioRepository(fabrica);
    }

    public ValueTask DisposeAsync() => _baseDeDatos.DisposeAsync();

    [Fact]
    public async Task PrimerUso_GuardaAccesoYConfiguracionJuntos()
    {
        (await _accesos.ExisteAsync(Cancelacion)).ShouldBeFalse();

        await _accesos.CrearPrimerUsoAsync(NuevoAcceso(), ConfiguracionNegocio.Crear("Mi Negocio").Valor, Cancelacion);

        (await _accesos.ExisteAsync(Cancelacion)).ShouldBeTrue();
        var acceso = await _accesos.ObtenerAsync(Cancelacion);
        acceso!.Contrasena.Hash.ShouldBe(new byte[] { 1, 2, 3 });
        acceso.CodigoRecuperacion.Iteraciones.ShouldBe(600_000);
        acceso.FechaCreacion.ShouldBe(Fecha);
        (await _configuraciones.ObtenerAsync(Cancelacion))!.NombreNegocio.ShouldBe("Mi Negocio");
    }

    [Fact]
    public async Task Acceso_SegundaFila_LaRechazaLaBaseDeDatos()
    {
        await _accesos.CrearPrimerUsoAsync(NuevoAcceso(), ConfiguracionNegocio.Crear("Mi Negocio").Valor, Cancelacion);

        await using var contexto = _baseDeDatos.NuevoContexto();
        contexto.Accesos.Add(NuevoAcceso());

        await Should.ThrowAsync<DbUpdateException>(() => contexto.SaveChangesAsync(Cancelacion));
    }

    [Fact]
    public async Task Acceso_ActualizarContrasena_SeGuarda()
    {
        await _accesos.CrearPrimerUsoAsync(NuevoAcceso(), ConfiguracionNegocio.Crear("Mi Negocio").Valor, Cancelacion);
        var acceso = (await _accesos.ObtenerAsync(Cancelacion))!;

        acceso.CambiarContrasena(new SecretoProtegido([9, 9], [8, 8], 700_000), Fecha.AddDays(1));
        await _accesos.ActualizarAsync(acceso, Cancelacion);

        var leido = (await _accesos.ObtenerAsync(Cancelacion))!;
        leido.Contrasena.Hash.ShouldBe(new byte[] { 9, 9 });
        leido.Contrasena.Iteraciones.ShouldBe(700_000);
        leido.FechaUltimoCambio.ShouldBe(Fecha.AddDays(1));
    }

    [Fact]
    public async Task Configuracion_ActualizarDatos_SeGuardan()
    {
        await _accesos.CrearPrimerUsoAsync(NuevoAcceso(), ConfiguracionNegocio.Crear("Mi Negocio").Valor, Cancelacion);
        var configuracion = (await _configuraciones.ObtenerAsync(Cancelacion))!;

        configuracion.ActualizarDatos(
            "Mi Negocio",
            new DatosDelRecibo("900123456", "3001234567", "Calle 10", Mensaje: null, FormatoDeRecibo.Tirilla));
        await _configuraciones.ActualizarAsync(configuracion, Cancelacion);

        var leida = (await _configuraciones.ObtenerAsync(Cancelacion))!;
        leida.Documento.ShouldBe("900123456");
        leida.Telefono.ShouldBe("3001234567");
    }

    [Fact]
    public async Task Configuracion_GuardaYLeePaletaReciboYAsistente()
    {
        await _accesos.CrearPrimerUsoAsync(NuevoAcceso(), ConfiguracionNegocio.Crear("Mi Negocio").Valor, Cancelacion);
        var configuracion = (await _configuraciones.ObtenerAsync(Cancelacion))!;

        configuracion.CambiarPaleta(Paleta.Vino);
        configuracion.ActualizarDatos(
            "Mi Negocio",
            new DatosDelRecibo(null, null, null, "Gracias por su compra", FormatoDeRecibo.MediaCarta));
        configuracion.CompletarAsistente();
        await _configuraciones.ActualizarAsync(configuracion, Cancelacion);

        var leida = (await _configuraciones.ObtenerAsync(Cancelacion))!;
        leida.Paleta.ShouldBe(Paleta.Vino);
        leida.MensajeDelRecibo.ShouldBe("Gracias por su compra");
        leida.FormatoDelRecibo.ShouldBe(FormatoDeRecibo.MediaCarta);
        leida.AsistenteCompletado.ShouldBeTrue();
    }

    [Fact]
    public async Task Configuracion_FormatoDeReciboDesconocido_LoRechazaLaBaseDeDatos()
    {
        await _accesos.CrearPrimerUsoAsync(NuevoAcceso(), ConfiguracionNegocio.Crear("Mi Negocio").Valor, Cancelacion);
        await using var contexto = _baseDeDatos.NuevoContexto();

        var error = await Should.ThrowAsync<SqliteException>(() => contexto.Database.ExecuteSqlAsync(
            $"UPDATE ConfiguracionNegocio SET FormatoDelRecibo = 3", Cancelacion));

        error.Message.ShouldContain("CK_ConfiguracionNegocio_FormatoDelRecibo");
    }

    private static Acceso NuevoAcceso() =>
        new(new SecretoProtegido([1, 2, 3], [4, 5, 6], 600_000), new SecretoProtegido([7], [8], 600_000), Fecha);
}
