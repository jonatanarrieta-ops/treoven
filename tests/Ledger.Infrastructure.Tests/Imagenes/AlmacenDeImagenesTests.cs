using System.Windows.Media;
using System.Windows.Media.Imaging;
using Ledger.Infrastructure.Almacenamiento;
using Ledger.Infrastructure.Imagenes;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ledger.Infrastructure.Tests.Imagenes;

public sealed class AlmacenDeImagenesTests : IDisposable
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "Ledger.Pruebas", Guid.NewGuid().ToString("N"));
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
        string origen = CrearJpeg(ancho, alto);

        var resultado = await _almacen.GuardarAsync(origen, Cancelacion);

        Dimensiones(_almacen.RutaDetalle(resultado.Valor)).ShouldBe((anchoDetalle, altoDetalle));
        Dimensiones(_almacen.RutaMiniatura(resultado.Valor)).ShouldBe((anchoMiniatura, altoMiniatura));
    }

    [Fact]
    public async Task Guardar_ImagenPequena_NoLaAgranda()
    {
        var resultado = await _almacen.GuardarAsync(CrearJpeg(100, 50), Cancelacion);

        Dimensiones(_almacen.RutaDetalle(resultado.Valor)).ShouldBe((100, 50));
    }

    [Fact]
    public async Task Guardar_PngTransparente_QuedaConFondoBlanco()
    {
        var resultado = await _almacen.GuardarAsync(CrearPngTransparente(200, 200), Cancelacion);

        var (rojo, verde, azul) = ColorEn(_almacen.RutaDetalle(resultado.Valor), 100, 100);
        rojo.ShouldBeGreaterThan(245);
        verde.ShouldBeGreaterThan(245);
        azul.ShouldBeGreaterThan(245);
    }

    [Fact]
    public async Task Guardar_FotoConOrientacionExif_LaEndereza()
    {
        // Guardada acostada (400 x 200, arriba roja y abajo azul) con la marca "girar 90° a la derecha".
        string origen = CrearJpeg(400, 200, orientacionExif: 6);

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
    public async Task Eliminar_BorraDetalleYMiniatura()
    {
        var resultado = await _almacen.GuardarAsync(CrearJpeg(300, 300), Cancelacion);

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

    private string CrearJpeg(int ancho, int alto, ushort? orientacionExif = null)
    {
        int paso = ancho * 3;
        var pixeles = new byte[paso * alto];
        for (int y = 0; y < alto; y++)
        {
            for (int x = 0; x < ancho; x++)
            {
                int i = (y * paso) + (x * 3);
                bool mitadSuperior = y < alto / 2;
                pixeles[i] = mitadSuperior ? (byte)0 : (byte)255;      // azul
                pixeles[i + 2] = mitadSuperior ? (byte)255 : (byte)0;  // rojo
            }
        }

        var imagen = BitmapSource.Create(ancho, alto, 96, 96, PixelFormats.Bgr24, null, pixeles, paso);
        BitmapMetadata? metadatos = null;
        if (orientacionExif is ushort orientacion)
        {
            metadatos = new BitmapMetadata("jpg");
            metadatos.SetQuery("/app1/ifd/{ushort=274}", orientacion);
        }

        var codificador = new JpegBitmapEncoder { QualityLevel = 95 };
        codificador.Frames.Add(BitmapFrame.Create(imagen, null, metadatos, null));
        return Guardar(codificador, ".jpg");
    }

    private string CrearPngTransparente(int ancho, int alto)
    {
        var pixeles = new byte[ancho * 4 * alto];
        var imagen = BitmapSource.Create(ancho, alto, 96, 96, PixelFormats.Bgra32, null, pixeles, ancho * 4);
        var codificador = new PngBitmapEncoder();
        codificador.Frames.Add(BitmapFrame.Create(imagen));
        return Guardar(codificador, ".png");
    }

    private string Guardar(BitmapEncoder codificador, string extension)
    {
        string ruta = Path.Combine(_carpeta, Guid.NewGuid().ToString("N") + extension);
        using var archivo = File.Create(ruta);
        codificador.Save(archivo);
        return ruta;
    }

    private static (int Ancho, int Alto) Dimensiones(string ruta)
    {
        using var archivo = File.OpenRead(ruta);
        var marco = BitmapFrame.Create(archivo, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        return (marco.PixelWidth, marco.PixelHeight);
    }

    private static (int Rojo, int Verde, int Azul) ColorEn(string ruta, int x, int y)
    {
        using var archivo = File.OpenRead(ruta);
        var marco = new FormatConvertedBitmap(
            BitmapFrame.Create(archivo, BitmapCreateOptions.None, BitmapCacheOption.OnLoad), PixelFormats.Bgr24, null, 0);
        var pixel = new byte[3];
        marco.CopyPixels(new System.Windows.Int32Rect(x, y, 1, 1), pixel, 3, 0);
        return (pixel[2], pixel[1], pixel[0]);
    }
}
