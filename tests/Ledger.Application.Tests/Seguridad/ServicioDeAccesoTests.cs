using Ledger.Application.Seguridad;
using Ledger.Application.Tests.Dobles;

namespace Ledger.Application.Tests.Seguridad;

public sealed class ServicioDeAccesoTests
{
    private const string Contrasena = "clave2026";
    private const string PrimerCodigo = "ABCDEFGHJKMNPQRSTUVW";
    private const string SegundoCodigo = "23456789ABCDEFGHJKMN";
    private const string TercerCodigo = "MNPQRSTUVWXYZ2345678";

    private static readonly DateTimeOffset Inicio = new(2026, 12, 2, 9, 0, 0, TimeSpan.FromHours(-5));

    private readonly RepositorioEnMemoria _repositorio = new();
    private readonly RelojDePrueba _reloj = new(Inicio);
    private readonly ServicioDeAcceso _servicio;

    public ServicioDeAccesoTests()
    {
        _servicio = new ServicioDeAcceso(
            _repositorio, new ProtectorRapido(), new GeneradorPredecible(PrimerCodigo, SegundoCodigo, TercerCodigo), _reloj);
    }

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ObtenerEstado_SinConfigurar_PidePrimerUso()
    {
        (await _servicio.ObtenerEstadoAsync(Cancelacion)).ShouldBe(EstadoDeAcceso.RequierePrimerUso);
    }

    [Fact]
    public async Task PrimerUso_Valido_GuardaNegocioYAccesoYDevuelveElCodigoFormateado()
    {
        var resultado = await _servicio.ConfigurarPrimerUsoAsync("Mi Negocio", Contrasena, Contrasena, Cancelacion);

        resultado.Valor.ShouldBe("ABCDE-FGHJK-MNPQR-STUVW");
        _repositorio.Configuracion!.NombreNegocio.ShouldBe("Mi Negocio");
        _repositorio.Acceso!.FechaCreacion.ShouldBe(Inicio.DateTime);
        (await _servicio.ObtenerEstadoAsync(Cancelacion)).ShouldBe(EstadoDeAcceso.RequiereContrasena);
    }

    [Fact]
    public async Task PrimerUso_NoGuardaLaContrasenaEnTexto()
    {
        await ConfigurarAsync();

        var guardado = _repositorio.Acceso!.Contrasena.Hash;
        System.Text.Encoding.UTF8.GetString(guardado).ShouldNotContain(Contrasena);
    }

    [Theory]
    [InlineData("", Contrasena, Contrasena, "nombre del negocio")]
    [InlineData("Mi Negocio", "corta", "corta", "al menos 8")]
    [InlineData("Mi Negocio", Contrasena, "otra-cosa", "confirmación")]
    public async Task PrimerUso_ConDatosInvalidos_FallaSinGuardarNada(
        string nombre, string contrasena, string confirmacion, string mensajeEsperado)
    {
        var resultado = await _servicio.ConfigurarPrimerUsoAsync(nombre, contrasena, confirmacion, Cancelacion);

        resultado.Error!.ShouldContain(mensajeEsperado);
        _repositorio.Acceso.ShouldBeNull();
        _repositorio.Configuracion.ShouldBeNull();
    }

    [Fact]
    public async Task PrimerUso_DosVeces_ElSegundoFalla()
    {
        await ConfigurarAsync();

        var resultado = await _servicio.ConfigurarPrimerUsoAsync("Otro", "otraclave1", "otraclave1", Cancelacion);

        resultado.Error.ShouldBe("El acceso ya está configurado.");
        _repositorio.Configuracion!.NombreNegocio.ShouldBe("Mi Negocio");
    }

    [Theory]
    [InlineData(Contrasena, true)]
    [InlineData("clave2025", false)]
    [InlineData("CLAVE2026", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public async Task IniciarSesion_SoloConLaContrasenaExacta(string? escrita, bool esperado)
    {
        await ConfigurarAsync();

        var resultado = await _servicio.IniciarSesionAsync(escrita, Cancelacion);

        resultado.EsExitoso.ShouldBe(esperado);
        if (!esperado)
        {
            resultado.Error.ShouldBe("La contraseña no es correcta.");
        }
    }

    [Fact]
    public async Task CambiarContrasena_ConLaActualCorrecta_LaReemplaza()
    {
        await ConfigurarAsync();
        _reloj.Avanzar(TimeSpan.FromDays(3));

        var resultado = await _servicio.CambiarContrasenaAsync(Contrasena, "nueva-clave", "nueva-clave", Cancelacion);

        resultado.EsExitoso.ShouldBeTrue();
        (await _servicio.IniciarSesionAsync("nueva-clave", Cancelacion)).EsExitoso.ShouldBeTrue();
        (await _servicio.IniciarSesionAsync(Contrasena, Cancelacion)).EsExitoso.ShouldBeFalse();
        _repositorio.Acceso!.FechaUltimoCambio.ShouldBe(Inicio.AddDays(3).DateTime);
    }

    [Fact]
    public async Task CambiarContrasena_ConLaActualIncorrecta_NoCambiaNada()
    {
        await ConfigurarAsync();

        var resultado = await _servicio.CambiarContrasenaAsync("equivocada", "nueva-clave", "nueva-clave", Cancelacion);

        resultado.Error.ShouldBe("La contraseña actual no es correcta.");
        (await _servicio.IniciarSesionAsync(Contrasena, Cancelacion)).EsExitoso.ShouldBeTrue();
    }

    [Fact]
    public async Task CambiarContrasena_NuevaQueNoCumpleLaPolitica_Falla()
    {
        await ConfigurarAsync();

        var resultado = await _servicio.CambiarContrasenaAsync(Contrasena, "corta", "corta", Cancelacion);

        resultado.Error!.ShouldContain("al menos 8");
    }

    [Theory]
    [InlineData("ABCDE-FGHJK-MNPQR-STUVW")]
    [InlineData("abcde fghjk mnpqr stuvw")]
    public async Task Recuperar_ConElCodigo_CreaContrasenaNuevaYReemplazaElCodigo(string codigoEscrito)
    {
        await ConfigurarAsync();

        var resultado = await _servicio.RecuperarAccesoAsync(codigoEscrito, "clave-nueva", "clave-nueva", Cancelacion);

        resultado.Valor.ShouldBe("23456-789AB-CDEFG-HJKMN");
        (await _servicio.IniciarSesionAsync("clave-nueva", Cancelacion)).EsExitoso.ShouldBeTrue();
    }

    [Fact]
    public async Task Recuperar_ElCodigoUsado_YaNoSirveOtraVez()
    {
        await ConfigurarAsync();
        await _servicio.RecuperarAccesoAsync(PrimerCodigo, "clave-nueva", "clave-nueva", Cancelacion);

        var segundoIntento = await _servicio.RecuperarAccesoAsync(PrimerCodigo, "otra-clave", "otra-clave", Cancelacion);

        segundoIntento.Error.ShouldBe("El código de recuperación no es correcto.");
    }

    [Theory]
    [InlineData("ABCDE-FGHJK-MNPQR-STUVX")]
    [InlineData("ABC")]
    [InlineData(null)]
    public async Task Recuperar_ConCodigoIncorrecto_NoCambiaLaContrasena(string? codigo)
    {
        await ConfigurarAsync();

        var resultado = await _servicio.RecuperarAccesoAsync(codigo, "clave-nueva", "clave-nueva", Cancelacion);

        resultado.Error.ShouldBe("El código de recuperación no es correcto.");
        (await _servicio.IniciarSesionAsync(Contrasena, Cancelacion)).EsExitoso.ShouldBeTrue();
    }

    [Fact]
    public async Task GenerarNuevoCodigo_ConLaContrasena_InvalidaElAnterior()
    {
        await ConfigurarAsync();

        var resultado = await _servicio.GenerarNuevoCodigoAsync(Contrasena, Cancelacion);

        resultado.Valor.ShouldBe("23456-789AB-CDEFG-HJKMN");
        (await _servicio.RecuperarAccesoAsync(PrimerCodigo, "clave-nueva", "clave-nueva", Cancelacion))
            .EsExitoso.ShouldBeFalse();
        (await _servicio.RecuperarAccesoAsync(SegundoCodigo, "clave-nueva", "clave-nueva", Cancelacion))
            .EsExitoso.ShouldBeTrue();
    }

    [Fact]
    public async Task GenerarNuevoCodigo_SinLaContrasenaCorrecta_Falla()
    {
        await ConfigurarAsync();

        var resultado = await _servicio.GenerarNuevoCodigoAsync("equivocada", Cancelacion);

        resultado.Error.ShouldBe("La contraseña no es correcta.");
    }

    [Fact]
    public async Task IniciarSesion_SinPrimerUso_EsUnErrorDeProgramacion()
    {
        await Should.ThrowAsync<InvalidOperationException>(() => _servicio.IniciarSesionAsync(Contrasena, Cancelacion));
    }

    private async Task ConfigurarAsync() =>
        (await _servicio.ConfigurarPrimerUsoAsync("Mi Negocio", Contrasena, Contrasena, Cancelacion))
            .EsExitoso.ShouldBeTrue();

    private sealed class RelojDePrueba(DateTimeOffset ahora) : TimeProvider
    {
        private DateTimeOffset _ahora = ahora;

        public override TimeZoneInfo LocalTimeZone { get; } =
            TimeZoneInfo.CreateCustomTimeZone("Colombia", TimeSpan.FromHours(-5), "Colombia", "Colombia");

        public override DateTimeOffset GetUtcNow() => _ahora.ToUniversalTime();

        public void Avanzar(TimeSpan tiempo) => _ahora += tiempo;
    }
}
