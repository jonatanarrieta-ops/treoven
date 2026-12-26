using System.Security.AccessControl;
using System.Security.Principal;
using Treoven.Domain.Configuracion;
using Treoven.Infrastructure.Almacenamiento;
using Treoven.Infrastructure.Persistencia;
using Treoven.Infrastructure.Respaldos;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Treoven.Infrastructure.Tests.Respaldos;

// Cada prueba deja la carpeta como quedaría si se va la luz en un paso, abre el programa y revisa que la base y las fotos
// sean del mismo día: el "viejo" (lo de antes) o el "nuevo" (lo del respaldo).
public sealed class RestauracionAMediasTests : IAsyncLifetime
{
    private readonly RutasDeDatos _rutas =
        new(Path.Combine(Path.GetTempPath(), "Ivranoq.Pruebas", Guid.NewGuid().ToString("N")));

    private FabricaDeContextos _fabrica = null!;
    private CambioDeDatos _cambio = null!;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    private string Imagenes => Path.Combine(_rutas.CarpetaRaiz, "imagenes");

    private string Anteriores => Imagenes + ".anteriores";

    private string Nuevas => Imagenes + ".restaurando";

    private string BaseNueva => Path.Combine(_rutas.CarpetaRaiz, "nueva.db");

    public async ValueTask InitializeAsync()
    {
        _fabrica = new FabricaDeContextos(_rutas.ArchivoBaseDeDatos);
        _cambio = new CambioDeDatos(_rutas, NullLogger<CambioDeDatos>.Instance);
        await AbrirElProgramaAsync();
        await AgregarMetodoAsync("nuevo");
        SqliteConnection.ClearAllPools();
        await using (var origen = new SqliteConnection(ConexionSqlite.CadenaPara(_rutas.ArchivoBaseDeDatos)))
        await using (var destino = new SqliteConnection(ConexionSqlite.CadenaPara(BaseNueva)))
        {
            await origen.OpenAsync(Cancelacion);
            await destino.OpenAsync(Cancelacion);
            origen.BackupDatabase(destino);
        }

        await CambiarMetodoAsync("nuevo", "viejo");
        SqliteConnection.ClearAllPools();
        await GuardarFotoAsync(Imagenes, "viejo");
        await GuardarFotoAsync(Nuevas, "nuevo");
    }

    public ValueTask DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        foreach (string archivo in Directory.GetFiles(_rutas.CarpetaRaiz, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(archivo, FileAttributes.Normal);
        }

        Directory.Delete(_rutas.CarpetaRaiz, recursive: true);
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task Reemplazar_SinProblemas_DejaTodoNuevoYNadaSuelto()
    {
        _cambio.Reemplazar(BaseNueva);

        await DebeQuedarAsync("nuevo");
        Ejecutar(BaseNueva, "PRAGMA user_version").ShouldBe(1L);
    }

    [Fact]
    public async Task Inicializar_SiSeCortoSacandoLasFotosDelRespaldo_SigueConLoDeAntes()
    {
        await AbrirElProgramaAsync();

        await DebeQuedarAsync("viejo");
    }

    [Fact]
    public async Task Inicializar_SiSeCortoAlApartarLasFotos_DevuelveLasFotos()
    {
        Directory.Move(Imagenes, Anteriores);

        await AbrirElProgramaAsync();

        await DebeQuedarAsync("viejo");
    }

    [Fact]
    public async Task Inicializar_ConUnaRestauracionAMedias_DevuelveLasFotos()
    {
        Directory.Move(Imagenes, Anteriores);
        Directory.Move(Nuevas, Imagenes);

        await AbrirElProgramaAsync();

        await DebeQuedarAsync("viejo");
    }

    [Fact]
    public async Task Inicializar_SiNoHabiaFotosYSeCortoAntesDeLaBase_NoDejaLasDelRespaldo()
    {
        Directory.CreateDirectory(Anteriores);
        Directory.Delete(Imagenes, recursive: true);
        Directory.Move(Nuevas, Imagenes);

        await AbrirElProgramaAsync();

        (await MetodoAsync()).ShouldBe("viejo");
        Directory.GetFiles(Imagenes, "*", SearchOption.AllDirectories).ShouldBeEmpty();
    }

    [Fact]
    public async Task Inicializar_SiSeCortoConLaBaseYaCopiada_TerminaDeRestaurar()
    {
        Directory.Move(Imagenes, Anteriores);
        Directory.Move(Nuevas, Imagenes);
        PonerLaBaseNuevaConSuMarca();
        Directory.CreateDirectory(_rutas.CarpetaRecibos);
        string recibo = Path.Combine(_rutas.CarpetaRecibos, "Recibo 1.pdf");
        await File.WriteAllTextAsync(recibo, "viejo", Cancelacion);

        await AbrirElProgramaAsync();

        await DebeQuedarAsync("nuevo");
        File.Exists(recibo).ShouldBeFalse();
    }

    // Si la marca quedara puesta, el corte de una restauración siguiente parecería una terminada.
    [Fact]
    public async Task Inicializar_SiSeCortoAntesDeQuitarLaMarca_LaQuita()
    {
        PonerLaBaseNuevaConSuMarca();
        Directory.Move(Imagenes, Imagenes + ".para-borrar-0");
        Directory.Move(Nuevas, Imagenes);

        await AbrirElProgramaAsync();

        await DebeQuedarAsync("nuevo");
    }

    [Fact]
    public async Task Inicializar_SiOtroProgramaNoDejaDevolverLasFotos_NoAbreYLuegoSeRecupera()
    {
        Directory.Move(Imagenes, Anteriores);
        Directory.Move(Nuevas, Imagenes);

        await using (AbrirFoto(Anteriores))
        {
            (await Should.ThrowAsync<DatosQueNoSeAbrenException>(AbrirElProgramaAsync)).Message.ShouldContain("quedó a medias");
        }

        await AbrirElProgramaAsync();
        await DebeQuedarAsync("viejo");
    }

    [Fact]
    public async Task Restaurar_SiNoSePuedenPonerLasFotosNuevas_DevuelveLasDeAntes()
    {
        await using (AbrirFoto(Nuevas))
        {
            Should.Throw<IOException>(() => _cambio.Reemplazar(BaseNueva));
            (await FotoAsync()).ShouldBe("viejo");
        }

        await AbrirElProgramaAsync();
        await DebeQuedarAsync("viejo");
    }

    [Fact]
    public async Task Restaurar_SiNoSePuedenBorrarLasFotosViejas_TerminaBien()
    {
        // Una carpeta con un archivo de solo lectura se puede mover, pero no borrar.
        File.SetAttributes(Foto(Imagenes), FileAttributes.ReadOnly);

        _cambio.Reemplazar(BaseNueva);

        (await MetodoAsync(), await FotoAsync()).ShouldBe(("nuevo", "nuevo"));
        File.SetAttributes(Directory.GetFiles(_rutas.CarpetaRaiz, "foto.jpg", SearchOption.AllDirectories)
            .Single(f => f != Foto(Imagenes)), FileAttributes.Normal);
        await AbrirElProgramaAsync();
        await DebeQuedarAsync("nuevo");
    }

    [Fact]
    public async Task Restaurar_SiNoSePuedeVerQueSobro_TerminaBien()
    {
        var carpeta = new DirectoryInfo(_rutas.CarpetaRaiz);
        var sinPermiso = new FileSystemAccessRule(
            WindowsIdentity.GetCurrent().User!, FileSystemRights.ListDirectory, AccessControlType.Deny);
        CambiarPermisos(carpeta, p => p.AddAccessRule(sinPermiso));
        try
        {
            _cambio.Reemplazar(BaseNueva);
        }
        finally
        {
            CambiarPermisos(carpeta, p => p.RemoveAccessRuleSpecific(sinPermiso));
        }

        await AbrirElProgramaAsync();
        await DebeQuedarAsync("nuevo");
    }

    [Fact]
    public async Task Restaurar_ConOtraSinTerminarDeLimpiar_NoEmpieza()
    {
        PonerLaBaseNuevaConSuMarca();

        Should.Throw<IOException>(() => _cambio.Reemplazar(BaseNueva));

        (await FotoAsync()).ShouldBe("viejo");
    }

    private static void CambiarPermisos(DirectoryInfo carpeta, Action<DirectorySecurity> cambio)
    {
        var permisos = carpeta.GetAccessControl();
        cambio(permisos);
        carpeta.SetAccessControl(permisos);
    }

    private Task AbrirElProgramaAsync()
    {
        SqliteConnection.ClearAllPools();
        var almacen = new AlmacenDeRespaldos(_rutas, _fabrica, _cambio, NullLogger<AlmacenDeRespaldos>.Instance);
        return new InicializadorBaseDeDatos(_fabrica, _rutas, _cambio, almacen, TimeProvider.System).InicializarAsync(Cancelacion);
    }

    private async Task DebeQuedarAsync(string esperado)
    {
        (await MetodoAsync(), await FotoAsync()).ShouldBe((esperado, esperado));
        Directory.GetDirectories(_rutas.CarpetaRaiz, "imagenes*").ShouldBe([Imagenes]);
        SqliteConnection.ClearAllPools();
        ArchivoMarcado().ShouldBeFalse();
    }

    private void PonerLaBaseNuevaConSuMarca()
    {
        SqliteConnection.ClearAllPools();
        Ejecutar(BaseNueva, "PRAGMA user_version = 1");
        SqliteConnection.ClearAllPools();
        foreach (string sufijo in (string[])["", "-wal", "-shm"])
        {
            File.Delete(_rutas.ArchivoBaseDeDatos + sufijo);
        }

        File.Copy(BaseNueva, _rutas.ArchivoBaseDeDatos);
    }

    private bool ArchivoMarcado() => (long)Ejecutar(_rutas.ArchivoBaseDeDatos, "PRAGMA user_version")! != 0;

    private static object? Ejecutar(string archivo, string sql)
    {
        using var conexion = new SqliteConnection($"Data Source={archivo};Pooling=False");
        conexion.Open();
        using var comando = conexion.CreateCommand();
        comando.CommandText = sql;
        return comando.ExecuteScalar();
    }

    private static string Foto(string carpeta) => Path.Combine(carpeta, "productos", "foto.jpg");

    private Task<string> FotoAsync() => File.ReadAllTextAsync(Foto(Imagenes), Cancelacion);

    private static FileStream AbrirFoto(string carpeta) => new(Foto(carpeta), FileMode.Open, FileAccess.Read, FileShare.Read);

    private static async Task GuardarFotoAsync(string carpeta, string contenido)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Foto(carpeta))!);
        await File.WriteAllTextAsync(Foto(carpeta), contenido, Cancelacion);
    }

    private async Task<string> MetodoAsync()
    {
        await using var contexto = _fabrica.CreateDbContext();
        return await contexto.MetodosPago.Where(m => m.Nombre == "viejo" || m.Nombre == "nuevo")
            .Select(m => m.Nombre).SingleAsync(Cancelacion);
    }

    private async Task AgregarMetodoAsync(string nombre)
    {
        await using var contexto = _fabrica.CreateDbContext();
        contexto.MetodosPago.Add(new MetodoPago(nombre, 9, esEfectivo: false));
        await contexto.SaveChangesAsync(Cancelacion);
    }

    private async Task CambiarMetodoAsync(string actual, string nombre)
    {
        await using var contexto = _fabrica.CreateDbContext();
        await contexto.Database.ExecuteSqlAsync(
            $"UPDATE MetodoPago SET Nombre = {nombre} WHERE Nombre = {actual}", Cancelacion);
    }

    private sealed class FabricaDeContextos(string archivo) : IDbContextFactory<TreovenDbContext>
    {
        public TreovenDbContext CreateDbContext() =>
            new(new DbContextOptionsBuilder<TreovenDbContext>().UseSqlite(ConexionSqlite.CadenaPara(archivo)).Options);
    }
}
