using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Treoven.Desktop.Common;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Domain.Configuracion;

namespace Treoven.Desktop.Tests.Common;

[Collection(nameof(AplicacionDePrueba))]
public sealed class FotoDeProductoTests(AplicacionDePrueba aplicacion) : IDisposable
{
    private readonly string _carpeta = Directory.CreateTempSubdirectory("ivranoq-foto-").FullName;

    public void Dispose() => Directory.Delete(_carpeta, recursive: true);

    [Fact]
    public void TonoDeFoto_ElMismoNombre_DaSiempreElMismoTono()
    {
        TonoDeFoto.Recurso("Jean clásico azul").ShouldBe("TonoFoto4");
        TonoDeFoto.Recurso("  jean CLÁSICO azul ").ShouldBe("TonoFoto4");
    }

    [Fact]
    public void TonoDeFoto_ReparteLosNombres() =>
        Enumerable.Range(1, 80).Select(i => TonoDeFoto.Recurso($"Producto {i}")).Distinct().Count()
            .ShouldBe(TonoDeFoto.Cantidad);

    [Fact]
    public void Foto_SinRuta_MuestraIniciales() => ComprobarIniciales(null);

    [Fact]
    public void Foto_ConArchivoQueNoExiste_MuestraIniciales() => ComprobarIniciales(Path.Combine(_carpeta, "no.jpg"));

    [Fact]
    public void Foto_ConArchivoDanado_MuestraIniciales()
    {
        var ruta = Path.Combine(_carpeta, "danada.jpg");
        File.WriteAllText(ruta, "esto no es una imagen");

        ComprobarIniciales(ruta);
    }

    [Fact]
    public void Foto_ConArchivoValido_LlenaElCuadroReducida() => aplicacion.Ejecutar(() =>
    {
        var foto = new FotoDeProducto { Nombre = "Jean clásico azul", AnchoDePixeles = 40, Ruta = CrearImagen() };

        Pieza<Border>(foto, "Iniciales").Visibility.ShouldBe(Visibility.Collapsed);
        var relleno = Pieza<Border>(foto, "Imagen").Background.ShouldBeOfType<ImageBrush>();
        relleno.Stretch.ShouldBe(Stretch.UniformToFill);
        ((BitmapSource)relleno.ImageSource).PixelWidth.ShouldBe(40);
    });

    // Una lista recicla sus filas: la misma pieza pasa de un producto con foto a otro sin ella.
    [Fact]
    public void Foto_AlQuitarLaRuta_VuelveALasIniciales() => aplicacion.Ejecutar(() =>
    {
        var foto = new FotoDeProducto { Nombre = "Gorra plana", Ruta = CrearImagen() };

        foto.Ruta = null;

        Pieza<Border>(foto, "Iniciales").Visibility.ShouldBe(Visibility.Visible);
        Pieza<Border>(foto, "Imagen").Background.ShouldBeNull();
    });

    [Fact]
    public void Foto_AlCambiarElNombre_CambiaInicialesYTono() => aplicacion.Ejecutar(() =>
    {
        var foto = new FotoDeProducto { Nombre = "Jean clásico azul" };
        string otro = Enumerable.Range(1, 50).Select(i => $"Gorra {i}").First(n => TonoDeFoto.Recurso(n) != "TonoFoto4");

        foto.Nombre = otro;

        var iniciales = Pieza<Border>(foto, "Iniciales");
        ((TextBlock)iniciales.Child).Text.ShouldBe(Iniciales.De(otro));
        iniciales.Background.ShouldBe(System.Windows.Application.Current.FindResource(TonoDeFoto.Recurso(otro)));
    });

    [Fact]
    public void Foto_AlPonerleRuta_CambiaLasInicialesPorLaFoto() => aplicacion.Ejecutar(() =>
    {
        var foto = new FotoDeProducto { Nombre = "Gorra plana" };

        foto.Ruta = CrearImagen();

        Pieza<Border>(foto, "Iniciales").Visibility.ShouldBe(Visibility.Collapsed);
        Pieza<Border>(foto, "Imagen").Background.ShouldBeOfType<ImageBrush>();
    });

    private void ComprobarIniciales(string? ruta) => aplicacion.Ejecutar(() =>
    {
        var foto = new FotoDeProducto { Nombre = "Jean clásico azul", Ruta = ruta };

        var iniciales = Pieza<Border>(foto, "Iniciales");
        iniciales.Visibility.ShouldBe(Visibility.Visible);
        ((TextBlock)iniciales.Child).Text.ShouldBe("JC");
        iniciales.Background.ShouldBe(System.Windows.Application.Current.FindResource("TonoFoto4"));
    });

    private static T Pieza<T>(FotoDeProducto foto, string nombre)
        where T : FrameworkElement => foto.FindName(nombre).ShouldBeOfType<T>();

    private string CrearImagen()
    {
        var ruta = Path.Combine(_carpeta, "foto.png");
        var pixeles = BitmapSource.Create(80, 60, 96, 96, PixelFormats.Bgr32, null, new byte[80 * 60 * 4], 80 * 4);
        var codificador = new PngBitmapEncoder { Frames = { BitmapFrame.Create(pixeles) } };
        using var archivo = File.Create(ruta);
        codificador.Save(archivo);
        return ruta;
    }
}
