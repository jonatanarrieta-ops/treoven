using Ledger.Application.Configuracion;
using Ledger.Application.Tests.Dobles;
using Ledger.Domain.Common;
using Ledger.Domain.Configuracion;

namespace Ledger.Application.Tests.Configuracion;

public sealed class ServicioDeConfiguracionTests
{
    private readonly RepositorioEnMemoria _repositorio = new()
    {
        Configuracion = ConfiguracionNegocio.Crear("Mi Negocio").Valor,
    };

    private readonly LogosFalsos _logos = new();
    private readonly ServicioDeConfiguracion _servicio;

    public ServicioDeConfiguracionTests() => _servicio = new ServicioDeConfiguracion(_repositorio, _logos);

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Guardar_DatosValidos_SeLeenIgual()
    {
        var datos = new DatosNegocio(
            "Mi Negocio",
            new DatosDelRecibo(
                "900123456", "3001234567", "Calle 10 # 20-30", "Gracias por su compra", FormatoDeRecibo.MediaCarta));

        (await _servicio.GuardarAsync(datos, Cancelacion)).EsExitoso.ShouldBeTrue();

        (await _servicio.ObtenerAsync(Cancelacion)).ShouldBe(datos);
        _repositorio.Actualizaciones.ShouldBe(1);
    }

    // El límite es inclusivo: el campo de la pantalla deja escribir justo esa cantidad.
    [Fact]
    public async Task Guardar_ConUnMensajeDe200Caracteres_LoConserva()
    {
        string mensaje = new('a', 200);

        var resultado = await _servicio.GuardarAsync(
            new DatosNegocio("Mi Negocio", new DatosDelRecibo(null, null, null, mensaje, FormatoDeRecibo.Tirilla)),
            Cancelacion);

        resultado.EsExitoso.ShouldBeTrue();
        (await _servicio.ObtenerAsync(Cancelacion)).Recibo.Mensaje.ShouldBe(mensaje);
    }

    [Fact]
    public async Task Guardar_SinNombre_FallaSinGuardar()
    {
        var resultado = await _servicio.GuardarAsync(
            new DatosNegocio(" ", new DatosDelRecibo(null, null, null, null, FormatoDeRecibo.Tirilla)), Cancelacion);

        resultado.Error.ShouldBe("Escriba el nombre del negocio.");
        _repositorio.Actualizaciones.ShouldBe(0);
    }

    [Fact]
    public async Task CambiarLogo_GuardaElNuevoYBorraElAnterior()
    {
        await _servicio.CambiarLogoAsync("primero.png", Cancelacion);
        await _servicio.CambiarLogoAsync("segundo.png", Cancelacion);

        _repositorio.Configuracion!.Logo.ShouldBe("logo-2.png");
        _logos.Eliminados.ShouldBe(["logo-1.png"]);
    }

    [Fact]
    public async Task CambiarLogo_SinArchivo_VuelveAlDeLaMarca()
    {
        await _servicio.CambiarLogoAsync("primero.png", Cancelacion);

        await _servicio.CambiarLogoAsync(null, Cancelacion);

        _repositorio.Configuracion!.Logo.ShouldBeNull();
        (await _servicio.ObtenerIdentidadAsync(Cancelacion)).RutaDelLogo.ShouldBeNull();
    }

    [Fact]
    public async Task CambiarLogo_ArchivoQueNoEsImagen_NoCambiaNada()
    {
        var resultado = await _servicio.CambiarLogoAsync("notas.txt", Cancelacion);

        resultado.EsExitoso.ShouldBeFalse();
        _repositorio.Actualizaciones.ShouldBe(0);
    }

    [Fact]
    public async Task ObtenerIdentidad_AntesDelPrimerUso_DaPetroleoSinNombreNiLogo()
    {
        _repositorio.Configuracion = null;

        var identidad = await _servicio.ObtenerIdentidadAsync(Cancelacion);

        identidad.ShouldBe(new IdentidadDelNegocio(NombreNegocio: null, RutaDelLogo: null, Paleta.Petroleo));
    }

    [Fact]
    public async Task ObtenerIdentidad_ConLogo_DaLaRutaDeSuArchivo()
    {
        _repositorio.Configuracion!.CambiarLogo($"logo-{Guid.NewGuid():N}.png");
        string archivo = _logos.Ruta(_repositorio.Configuracion.Logo!);
        await File.WriteAllBytesAsync(archivo, [], Cancelacion);
        try
        {
            (await _servicio.ObtenerIdentidadAsync(Cancelacion)).RutaDelLogo.ShouldBe(archivo);
        }
        finally
        {
            File.Delete(archivo);
        }
    }

    [Fact]
    public async Task ObtenerIdentidad_SiFaltaElArchivoDelLogo_DaRutaNula()
    {
        _repositorio.Configuracion!.CambiarLogo("borrado.png");

        var identidad = await _servicio.ObtenerIdentidadAsync(Cancelacion);

        identidad.ShouldBe(new IdentidadDelNegocio("Mi Negocio", RutaDelLogo: null, Paleta.Petroleo));
    }

    [Fact]
    public async Task CambiarPaleta_LaGuarda()
    {
        (await _servicio.CambiarPaletaAsync(Paleta.Bosque, Cancelacion)).EsExitoso.ShouldBeTrue();

        (await _servicio.ObtenerIdentidadAsync(Cancelacion)).Paleta.ShouldBe(Paleta.Bosque);
        _repositorio.Actualizaciones.ShouldBe(1);
    }

    [Fact]
    public async Task CambiarPaleta_QueNoExiste_FallaSinGuardar()
    {
        var resultado = await _servicio.CambiarPaletaAsync((Paleta)99, Cancelacion);

        resultado.EsExitoso.ShouldBeFalse();
        _repositorio.Actualizaciones.ShouldBe(0);
    }

    private sealed class LogosFalsos : IAlmacenDeLogo
    {
        private int _guardados;

        public List<string> Eliminados { get; } = [];

        public Task<Resultado<string>> GuardarAsync(string rutaOrigen, CancellationToken cancellationToken) =>
            Task.FromResult(rutaOrigen.EndsWith(".png", StringComparison.Ordinal)
                ? Resultado.Exito($"logo-{++_guardados}.png")
                : Resultado.Fallo<string>("El archivo no es una imagen válida o su formato no es compatible."));

        public string Ruta(string nombre) => Path.Combine(Path.GetTempPath(), "prueba-" + nombre);

        public void Eliminar(string nombre) => Eliminados.Add(nombre);
    }
}
