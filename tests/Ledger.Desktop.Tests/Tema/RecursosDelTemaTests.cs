using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Media;
using System.Xml.Linq;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Tests.Tema;

public partial class RecursosDelTemaTests
{
    private const string Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

    [Fact]
    public void NingunArchivoFueraDeTema_EscribeUnColor() =>
        Coincidencias(ColorEscrito(), ruta => !ruta.StartsWith("Tema" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .ShouldBeEmpty();

    // Con StaticResource o FindResource la pantalla se quedaría con el color de la paleta anterior.
    [Fact]
    public void LosRecursosDeLaPaleta_SeUsanComoDinamicos() =>
        Coincidencias(RecursoDePaletaEstatico(), _ => true).ShouldBeEmpty();

    // Un Page dentro de un Frame no hereda la fuente de la ventana.
    [Fact]
    public void CadaPaginaYVentana_DefineLaFuente()
    {
        var vistas = Vistas()
            .Where(v => v.Raiz.Name.LocalName is "Page" or "Window" or "FluentWindow")
            .ToList();
        vistas.ShouldNotBeEmpty();

        vistas.Where(v => (string?)v.Raiz.Attribute("FontFamily") != "{StaticResource FuenteInterfaz}")
            .Select(v => v.Archivo)
            .ShouldBeEmpty();
    }

    // Sin el estilo, un importe que no cabe en su columna se corta a la mitad y parece otro.
    [Fact]
    public void CadaColumnaDeTexto_RecortaConPuntos() =>
        Vistas()
            .SelectMany(v => v.Raiz.Descendants()
                .Where(e => e.Name.LocalName == "DataGridTextColumn"
                    && (string?)e.Attribute("ElementStyle") != "{StaticResource TextoDeCelda}")
                .Select(e => $"{v.Archivo}: {(string?)e.Attribute("Header")}"))
            .ShouldBeEmpty();

    // Las iniciales de un producto sin foto van en blanco sobre cualquiera de estos tonos.
    [Fact]
    public void LosTonosDeFoto_TienenContrasteConLetraBlanca()
    {
        var marca = Vistas().Single(v => v.Archivo == Path.Combine("Tema", "Marca.xaml")).Raiz;

        for (int i = 0; i < TonoDeFoto.Cantidad; i++)
        {
            var tono = marca.Elements().Single(e => (string?)e.Attribute(XName.Get("Key", Xaml)) == $"TonoFoto{i}");
            var color = (Color)ColorConverter.ConvertFromString((string)tono.Attribute("Color")!);

            PaletasTests.Contraste(Colors.White, color).ShouldBeGreaterThanOrEqualTo(4.5, $"TonoFoto{i}");
        }
    }

    [Theory]
    [InlineData("Background=\"{StaticResource BrochaMarca}\"", true)]
    [InlineData("Background=\"{StaticResource ResourceKey=BrochaMarca}\"", true)]
    [InlineData("borde.Background = (Brush)FindResource(\"BrochaMarca\");", true)]
    [InlineData("var brocha = TryFindResource( \"DegradadoMarca\") as Brush;", true)]
    [InlineData("Background=\"{DynamicResource BrochaMarca}\"", false)]
    [InlineData("borde.SetResourceReference(Border.BackgroundProperty, \"BrochaMarca\");", false)]
    [InlineData("texto.Foreground = (Brush)FindResource(\"BrochaTextoTitulo\");", false)]
    public void RecursoDePaletaEstatico_ReconoceLasDosFormas(string linea, bool esperado) =>
        RecursoDePaletaEstatico().IsMatch(linea).ShouldBe(esperado);

    private static IEnumerable<(string Archivo, XElement Raiz)> Vistas()
    {
        var raiz = Path.Combine(RaizDelRepositorio(), "src", "Ledger.Desktop");
        return Directory.EnumerateFiles(raiz, "*.xaml", SearchOption.AllDirectories)
            .Select(a => (Archivo: Path.GetRelativePath(raiz, a), Raiz: XDocument.Load(a).Root!));
    }

    private static List<string> Coincidencias(Regex patron, Func<string, bool> incluir)
    {
        var raiz = Path.Combine(RaizDelRepositorio(), "src", "Ledger.Desktop");
        var archivos = Directory.EnumerateFiles(raiz, "*", SearchOption.AllDirectories)
            .Where(a => Path.GetExtension(a) is ".xaml" or ".cs")
            .Select(a => Path.GetRelativePath(raiz, a))
            .Where(a => !a.Split(Path.DirectorySeparatorChar).Any(parte => parte is "bin" or "obj"))
            .ToList();
        archivos.ShouldNotBeEmpty();

        return
        [
            .. from archivo in archivos.Where(incluir)
               from linea in File.ReadLines(Path.Combine(raiz, archivo)).Select((texto, i) => (texto, numero: i + 1))
               where patron.IsMatch(linea.texto)
               select $"{archivo}:{linea.numero}: {linea.texto.Trim()}",
        ];
    }

    private static string RaizDelRepositorio()
    {
        var carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (carpeta is not null && !File.Exists(Path.Combine(carpeta.FullName, "Ledger.slnx")))
        {
            carpeta = carpeta.Parent;
        }

        return carpeta.ShouldNotBeNull("No se encontró Ledger.slnx.").FullName;
    }

    [GeneratedRegex(@"#[0-9A-Fa-f]{6,8}\b")]
    private static partial Regex ColorEscrito();

    [GeneratedRegex(
        @"(StaticResource\s+(ResourceKey=[""']?)?|FindResource\(\s*"")" +
        @"(BrochaMarca|BrochaMarcaOscuro|BrochaMarcaSuave|BrochaGraficaPrincipal|BrochaGraficaSecundaria|BrochaGraficaTenue|" +
        @"BrochaEncabezadoTabla|BrochaFilaElegida|TonoMarcaFondo|TonoMarcaIcono|DegradadoMarca)\b")]
    private static partial Regex RecursoDePaletaEstatico();
}
