using System.IO;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Treoven.Application.Productos;
using Treoven.Desktop.Common;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Desktop.Ventas.Vender;
using static Treoven.Desktop.Tests.Dobles.ArbolVisual;

namespace Treoven.Desktop.Tests.Common;

[Collection(nameof(AplicacionDePrueba))]
public sealed class LecturasDeLaFotoTests(AplicacionDePrueba aplicacion) : IDisposable
{
    private const string AnchoPrimero = "AnchoDePixeles='40' Ruta='{Binding RutaImagen}'";
    private const string RutaPrimero = "Ruta='{Binding RutaImagen}' AnchoDePixeles='40'";

    private readonly ImagenDePrueba _imagen = new();
    private readonly ImagenDePrueba _otra = new();

    public void Dispose()
    {
        _imagen.Dispose();
        _otra.Dispose();
    }

    [Theory]
    [InlineData(AnchoPrimero, 40)]
    [InlineData(RutaPrimero, 40)]
    [InlineData("Ruta='{Binding RutaImagen}'", 120)]
    [InlineData(null, 360)]
    public void EnUnaPlantilla_SeLeeUnaVezYConElAnchoPedido(string? atributos, int ancho) => aplicacion.Ejecutar(() =>
    {
        var plantilla = atributos is null ? LaDeVender() : Plantilla(atributos);

        LecturasAl(_imagen.Ruta, () => Mostrar(plantilla, _imagen.Ruta)).ShouldBe(1);
        AnchoLeido(Mostrar(plantilla, _imagen.Ruta)).ShouldBe(ancho);
    });

    // Una lista recicla sus filas: la misma pieza pasa de un producto a otro.
    [Fact]
    public void AlCambiarLaRuta_SeLeeLaNuevaUnaVez() => aplicacion.Ejecutar(() =>
    {
        var control = Mostrar(Plantilla(RutaPrimero), _imagen.Ruta);

        LecturasAl(_otra.Ruta, () => Poner(control, _otra.Ruta)).ShouldBe(1);
        Poner(control, _imagen.Ruta);
        AnchoLeido(control).ShouldBe(40);
    });

    private static DataTemplate Plantilla(string atributos) => (DataTemplate)XamlReader.Parse(
        $"""
        <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                      xmlns:comun='clr-namespace:Treoven.Desktop.Common;assembly=Ivranoq'>
          <comun:FotoDeProducto {atributos} />
        </DataTemplate>
        """);

    private static DataTemplate LaDeVender() => (DataTemplate)new ResourceDictionary
    {
        Source = new Uri("pack://application:,,,/Treoven;component/Ventas/Vender/EstilosDeVender.xaml"),
    }["PlantillaDeFicha"];

    private static ContentControl Mostrar(DataTemplate plantilla, string ruta)
    {
        var control = new ContentControl { ContentTemplate = plantilla };
        Poner(control, ruta);
        return control;
    }

    private static void Poner(ContentControl control, string ruta)
    {
        control.Content = new ProductoEnVitrina(
            new ProductoResumen(Guid.Empty, null, "Libreta", null, 1m, 2m, 3, null, "foto", Activo: true), ruta);
        control.Measure(new Size(200, 200));
        AplicacionDePrueba.Esperar();
    }

    private static int AnchoLeido(ContentControl control)
    {
        var foto = Descendientes<FotoDeProducto>(control).Single();
        return ((BitmapSource)((ImageBrush)((Border)foto.FindName("Imagen")).Background).ImageSource).PixelWidth;
    }

    // Con el archivo bloqueado, cada intento de leerlo lanza un error, y así se pueden contar.
    private static int LecturasAl(string ruta, Action accion)
    {
        int lecturas = 0;
        void Contar(object? origen, FirstChanceExceptionEventArgs e) =>
            lecturas += e.Exception is IOException && e.Exception.Message.Contains(ruta, StringComparison.OrdinalIgnoreCase) ? 1 : 0;

        using var bloqueo = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.None);
        AppDomain.CurrentDomain.FirstChanceException += Contar;
        try
        {
            accion();
        }
        finally
        {
            AppDomain.CurrentDomain.FirstChanceException -= Contar;
        }

        return lecturas;
    }
}
