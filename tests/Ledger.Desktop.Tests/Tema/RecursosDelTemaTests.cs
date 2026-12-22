using System.IO;
using System.Text.RegularExpressions;

namespace Ledger.Desktop.Tests.Tema;

public partial class RecursosDelTemaTests
{
    [Fact]
    public void NingunArchivoFueraDeTema_EscribeUnColor() =>
        Coincidencias(ColorEscrito(), ruta => !ruta.StartsWith("Tema" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .ShouldBeEmpty();

    // Con StaticResource o FindResource la pantalla se quedaría con el color de la paleta anterior.
    [Fact]
    public void LosRecursosDeLaPaleta_SeUsanComoDinamicos() =>
        Coincidencias(RecursoDePaletaEstatico(), _ => true).ShouldBeEmpty();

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
        @"(BrochaMarca|BrochaMarcaOscuro|BrochaMarcaSuave|BrochaGraficaPrincipal|BrochaGraficaSecundaria|" +
        @"BrochaEncabezadoTabla|BrochaFilaElegida|TonoMarcaFondo|TonoMarcaIcono|DegradadoMarca)\b")]
    private static partial Regex RecursoDePaletaEstatico();
}
