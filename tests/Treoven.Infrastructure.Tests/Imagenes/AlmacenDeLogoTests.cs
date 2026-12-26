using Treoven.Infrastructure.Almacenamiento;
using Treoven.Infrastructure.Imagenes;
using Microsoft.Extensions.Logging.Abstractions;
using static Treoven.Infrastructure.Tests.Imagenes.ImagenesDePrueba;

namespace Treoven.Infrastructure.Tests.Imagenes;

public sealed class AlmacenDeLogoTests : IDisposable
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "Ivranoq.Pruebas", Guid.NewGuid().ToString("N"));
    private readonly RutasDeDatos _rutas;
    private readonly AlmacenDeLogo _almacen;

    public AlmacenDeLogoTests()
    {
        _rutas = new RutasDeDatos(_carpeta);
        _almacen = new AlmacenDeLogo(_rutas, NullLogger<AlmacenDeLogo>.Instance);
        Directory.CreateDirectory(_rutas.CarpetaMarca);
    }

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    // Guardado acostado (arriba rojo y abajo azul) con la marca "girar 90° a la derecha", como hacen los celulares.
    [Fact]
    public async Task Guardar_LogoConOrientacionExif_LoEndereza()
    {
        string origen = CrearJpeg(_carpeta, 1000, 500, orientacionExif: 6);

        string logo = _almacen.Ruta((await _almacen.GuardarAsync(origen, Cancelacion)).Valor);

        Dimensiones(logo).ShouldBe((400, 800));
        ColorEn(logo, 300, 400).Rojo.ShouldBeGreaterThan(200);
        ColorEn(logo, 100, 400).Azul.ShouldBeGreaterThan(200);
    }

    [Fact]
    public async Task Guardar_UnLogoQueNoSePuedeLeer_LoDiceSinHablarDelFormato()
    {
        string origen = CrearJpeg(_carpeta, 300, 300);

        await using (new FileStream(origen, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            (await _almacen.GuardarAsync(origen, Cancelacion)).Error!.ShouldStartWith("No se pudo leer el logo.");
        }
    }

    [Fact]
    public void Guardar_ConElDiscoLleno_LoDiceYNoDejaNada()
    {
        string origen = CrearJpeg(_carpeta, 300, 300);

        NoDejarEscribir(_rutas.CarpetaMarca, () =>
            _almacen.GuardarAsync(origen, Cancelacion).GetAwaiter().GetResult()
                .Error!.ShouldStartWith("No se pudo guardar el logo."));

        Directory.GetFiles(_rutas.CarpetaMarca).ShouldBeEmpty();
    }

    public void Dispose() => Directory.Delete(_carpeta, recursive: true);
}
