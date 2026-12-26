using System.IO;
using Microsoft.Extensions.Logging.Abstractions;
using Treoven.Application.Configuracion;
using Treoven.Desktop.Common;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Domain.Configuracion;

namespace Treoven.Desktop.Tests.Common;

public sealed class MarcaDelNegocioTests : IDisposable
{
    private readonly string _archivoDelLogo = Path.Combine(Path.GetTempPath(), $"logo-{Guid.NewGuid():N}.png");
    private readonly ConfiguracionFalsa _configuracion = new();
    private readonly TemaFalso _tema = new();
    private readonly MarcaDelNegocio _marca;

    public MarcaDelNegocioTests() =>
        _marca = new MarcaDelNegocio(_configuracion, _tema, NullLogger<MarcaDelNegocio>.Instance);

    [Fact]
    public async Task Cargar_AntesDelPrimerUso_SeLlamaTreovenYAplicaPetroleo()
    {
        await _marca.CargarAsync();

        _marca.Nombre.ShouldBe("Treoven");
        _marca.Iniciales.ShouldBe("T");
        _marca.TieneLogo.ShouldBeFalse();
        _marca.EsDeLaTienda.ShouldBeFalse();
        _marca.Paleta.ShouldBe(Paleta.Petroleo);
        _tema.UltimaPaleta.ShouldBe(Paleta.Petroleo);
    }

    [Fact]
    public async Task Cargar_ConNegocio_TomaNombreInicialesYPaleta()
    {
        var avisados = new List<string?>();
        _marca.PropertyChanged += (_, e) => avisados.Add(e.PropertyName);
        _configuracion.Identidad = new IdentidadDelNegocio("Miscelánea La Esquina", RutaDelLogo: null, Paleta.Vino);

        await _marca.CargarAsync();

        _marca.Nombre.ShouldBe("Miscelánea La Esquina");
        _marca.Iniciales.ShouldBe("ME");
        _marca.EsDeLaTienda.ShouldBeTrue();
        _marca.Paleta.ShouldBe(Paleta.Vino);
        _tema.UltimaPaleta.ShouldBe(Paleta.Vino);
        avisados.ShouldContain(nameof(MarcaDelNegocio.Nombre));
        avisados.ShouldContain(nameof(MarcaDelNegocio.Iniciales));
        avisados.ShouldContain(nameof(MarcaDelNegocio.EsDeLaTienda));
    }

    [Fact]
    public async Task Cargar_ConUnLogo_LoMuestra()
    {
        using var imagen = new ImagenDePrueba();
        _configuracion.Identidad = new IdentidadDelNegocio("Mi Negocio", imagen.Ruta, Paleta.Petroleo);

        await _marca.CargarAsync();

        _marca.TieneLogo.ShouldBeTrue();
        _marca.Logo.ShouldNotBeNull();
    }

    // Vacío, texto con extensión de imagen, PNG cortado tras la firma y GIF que dice medir 65535 x 65535 (desborda).
    [Theory]
    [InlineData(new byte[0])]
    [InlineData(new byte[] { 0x65, 0x73, 0x74, 0x6F })]
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00 })]
    [InlineData(new byte[]
    {
        0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 0xFF, 0xFF, 0xFF, 0xFF, 0x80, 0x00, 0x00, 0x00, 0x00, 0x00, 0xFF, 0xFF,
        0xFF, 0x2C, 0x00, 0x00, 0x00, 0x00, 0xFF, 0xFF, 0xFF, 0xFF, 0x00, 0x02, 0x02, 0x4C, 0x01, 0x00, 0x3B,
    })]
    public async Task Cargar_ConUnLogoDanado_UsaLasIniciales(byte[] contenido)
    {
        await File.WriteAllBytesAsync(_archivoDelLogo, contenido, TestContext.Current.CancellationToken);
        _configuracion.Identidad = new IdentidadDelNegocio("Mi Negocio", _archivoDelLogo, Paleta.Petroleo);

        await _marca.CargarAsync();

        _marca.TieneLogo.ShouldBeFalse();
        _marca.Logo.ShouldBeNull();
        _marca.Iniciales.ShouldBe("MN");
    }

    [Fact]
    public async Task Cargar_SiElArchivoDelLogoDesaparecio_UsaLasIniciales()
    {
        _configuracion.Identidad = new IdentidadDelNegocio("Mi Negocio", _archivoDelLogo, Paleta.Petroleo);

        await _marca.CargarAsync();

        _marca.TieneLogo.ShouldBeFalse();
        _marca.Iniciales.ShouldBe("MN");
    }

    [Fact]
    public async Task CambiarPaleta_SiSeGuarda_LaAplica()
    {
        var resultado = await _marca.CambiarPaletaAsync(Paleta.Bosque);

        resultado.EsExitoso.ShouldBeTrue();
        _marca.Paleta.ShouldBe(Paleta.Bosque);
        _tema.UltimaPaleta.ShouldBe(Paleta.Bosque);
    }

    [Fact]
    public async Task CambiarPaleta_SiFalla_NoLaAplica()
    {
        await _marca.CargarAsync();
        _configuracion.ErrorAlCambiarPaleta = "Paleta desconocida.";

        var resultado = await _marca.CambiarPaletaAsync(Paleta.Bosque);

        resultado.Error.ShouldBe("Paleta desconocida.");
        _marca.Paleta.ShouldBe(Paleta.Petroleo);
        _tema.UltimaPaleta.ShouldBe(Paleta.Petroleo);
    }

    [Fact]
    public async Task CambiarLogo_SiSeGuarda_VuelveACargarLaIdentidad()
    {
        using var imagen = new ImagenDePrueba();
        await _marca.CargarAsync();

        var resultado = await _marca.CambiarLogoAsync(imagen.Ruta);

        resultado.EsExitoso.ShouldBeTrue();
        _marca.TieneLogo.ShouldBeTrue();
    }

    [Fact]
    public async Task CambiarLogo_SiFalla_ConservaElAnterior()
    {
        using var imagen = new ImagenDePrueba();
        _configuracion.Identidad = new IdentidadDelNegocio("Mi Negocio", imagen.Ruta, Paleta.Petroleo);
        await _marca.CargarAsync();
        var anterior = _marca.Logo;
        _configuracion.ErrorAlCambiarLogo = "No se encontró el archivo del logo.";

        var resultado = await _marca.CambiarLogoAsync(null);

        resultado.Error.ShouldBe("No se encontró el archivo del logo.");
        _marca.Logo.ShouldBeSameAs(anterior);
    }

    public void Dispose() => File.Delete(_archivoDelLogo);
}
