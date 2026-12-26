using Microsoft.Extensions.Logging.Abstractions;
using Treoven.Infrastructure.Almacenamiento;
using Treoven.Infrastructure.Imagenes;
using static Treoven.Infrastructure.Tests.Imagenes.ImagenesDePrueba;

namespace Treoven.Infrastructure.Tests.Imagenes;

public sealed class AlmacenDeImagenesTests : IDisposable
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "Treoven.Pruebas", Guid.NewGuid().ToString("N"));
    private readonly AlmacenDeImagenes _almacen;

    public AlmacenDeImagenesTests()
    {
        Directory.CreateDirectory(_carpeta);
        _almacen = new AlmacenDeImagenes(new RutasDeDatos(_carpeta), NullLogger<AlmacenDeImagenes>.Instance);
    }

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(1600, 1200, 1280, 960, 160, 120)]
    [InlineData(900, 1600, 720, 1280, 90, 160)]
    [InlineData(1170, 1532, 977, 1280, 122, 160)]
    public async Task Guardar_ReduceConservandoLaProporcion(
        int ancho, int alto, int anchoDetalle, int altoDetalle, int anchoMiniatura, int altoMiniatura)
    {
        string origen = CrearJpeg(_carpeta, ancho, alto);

        var resultado = await _almacen.GuardarAsync(origen, Cancelacion);

        Dimensiones(_almacen.RutaDetalle(resultado.Valor)).ShouldBe((anchoDetalle, altoDetalle));
        Dimensiones(_almacen.RutaMiniatura(resultado.Valor)).ShouldBe((anchoMiniatura, altoMiniatura));
    }

    [Fact]
    public async Task Guardar_ImagenPequena_NoLaAgranda()
    {
        var resultado = await _almacen.GuardarAsync(CrearJpeg(_carpeta, 100, 50), Cancelacion);

        Dimensiones(_almacen.RutaDetalle(resultado.Valor)).ShouldBe((100, 50));
    }

    [Fact]
    public async Task Guardar_PngTransparente_QuedaConFondoBlanco()
    {
        var resultado = await _almacen.GuardarAsync(CrearPngTransparente(_carpeta, 200, 200), Cancelacion);

        var (rojo, verde, azul) = ColorEn(_almacen.RutaDetalle(resultado.Valor), 100, 100);
        rojo.ShouldBeGreaterThan(245);
        verde.ShouldBeGreaterThan(245);
        azul.ShouldBeGreaterThan(245);
    }

    [Fact]
    public async Task Guardar_FotoConOrientacionExif_LaEndereza()
    {
        // Guardada acostada (400 x 200, arriba roja y abajo azul) con la marca "girar 90° a la derecha".
        string origen = CrearJpeg(_carpeta, 400, 200, orientacionExif: 6);

        var resultado = await _almacen.GuardarAsync(origen, Cancelacion);

        string detalle = _almacen.RutaDetalle(resultado.Valor);
        Dimensiones(detalle).ShouldBe((200, 400));
        ColorEn(detalle, 150, 200).Rojo.ShouldBeGreaterThan(200);
        ColorEn(detalle, 50, 200).Azul.ShouldBeGreaterThan(200);
    }

    [Fact]
    public async Task Guardar_ArchivoQueNoEsImagen_Falla()
    {
        string origen = Path.Combine(_carpeta, "notas.jpg");
        await File.WriteAllTextAsync(origen, "esto no es una imagen", Cancelacion);

        var resultado = await _almacen.GuardarAsync(origen, Cancelacion);

        resultado.Error!.ShouldContain("no es una imagen válida");
    }

    [Fact]
    public async Task Guardar_ArchivoInexistente_Falla()
    {
        var resultado = await _almacen.GuardarAsync(Path.Combine(_carpeta, "no-existe.jpg"), Cancelacion);

        resultado.Error.ShouldBe("No se encontró el archivo de la imagen.");
    }

    [Fact]
    public async Task Guardar_UnaFotoQueNoSePuedeLeer_LoDiceSinHablarDelFormato()
    {
        string origen = CrearJpeg(_carpeta, 300, 300);

        await using (new FileStream(origen, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            (await _almacen.GuardarAsync(origen, Cancelacion)).Error!.ShouldStartWith("No se pudo leer la foto.");
        }
    }

    [Fact]
    public void Guardar_SiNoCabeLaMiniatura_NoDejaLaFotoSuelta()
    {
        string origen = CrearJpeg(_carpeta, 300, 300);
        var rutas = new RutasDeDatos(_carpeta);
        Directory.CreateDirectory(rutas.CarpetaMiniaturas);

        NoDejarEscribir(rutas.CarpetaMiniaturas, () =>
            _almacen.GuardarAsync(origen, Cancelacion).GetAwaiter().GetResult()
                .Error!.ShouldStartWith("No se pudo guardar la foto."));

        Directory.GetFiles(rutas.CarpetaImagenesProductos, "*", SearchOption.AllDirectories).ShouldBeEmpty();
    }

    [Fact]
    public async Task Eliminar_BorraDetalleYMiniatura()
    {
        var resultado = await _almacen.GuardarAsync(CrearJpeg(_carpeta, 300, 300), Cancelacion);

        _almacen.Eliminar(resultado.Valor);

        File.Exists(_almacen.RutaDetalle(resultado.Valor)).ShouldBeFalse();
        File.Exists(_almacen.RutaMiniatura(resultado.Valor)).ShouldBeFalse();
    }

    [Theory]
    [InlineData("..\\..\\Windows\\win.ini")]
    [InlineData("foto")]
    public void Rutas_ConIdentificadorQueNoEsGuid_Lanza(string imagenId)
    {
        Should.Throw<ArgumentException>(() => _almacen.RutaDetalle(imagenId));
    }

    public void Dispose() => Directory.Delete(_carpeta, recursive: true);
}
