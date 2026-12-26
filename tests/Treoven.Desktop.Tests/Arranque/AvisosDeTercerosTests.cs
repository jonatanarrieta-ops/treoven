using System.IO;
using System.Text.Json;

namespace Treoven.Desktop.Tests.Arranque;

public class AvisosDeTercerosTests
{
    private const string InicioDeVersion = "Versión ";
    private const string InicioDeBiblioteca = "- ";

    [Fact]
    public void CadaBiblioteca_TieneSuAviso()
    {
        var bibliotecas = BibliotecasDelPrograma();
        var avisadas = BibliotecasConAviso();

        bibliotecas.ShouldNotBeEmpty();
        var faltan = bibliotecas.Except(avisadas);
        faltan.ShouldBeEmpty($"Falta en licencias/AVISOS-DE-TERCEROS.txt: {string.Join(", ", faltan)}");
    }

    [Fact]
    public void LasLetrasSinLicencia_NoVanConElPrograma()
    {
        File.ReadAllText(EnLaSalida("Treoven.deps.json")).ShouldNotContain("PdfSharp.WPFonts");
        File.Exists(EnLaSalida("PdfSharp.WPFonts.dll")).ShouldBeFalse();
    }

    private static List<string> BibliotecasDelPrograma()
    {
        using var dependencias = JsonDocument.Parse(File.ReadAllText(EnLaSalida("Treoven.deps.json")));

        return [.. dependencias.RootElement.GetProperty("libraries").EnumerateObject()
            .Where(b => b.Value.GetProperty("type").GetString() == "package")
            .Select(b => b.Name)];
    }

    private static HashSet<string> BibliotecasConAviso()
    {
        var avisadas = new HashSet<string>();
        var version = "";
        foreach (var linea in File.ReadLines(EnLaSalida("licencias", "AVISOS-DE-TERCEROS.txt")))
        {
            if (linea.StartsWith(InicioDeVersion, StringComparison.Ordinal))
            {
                version = linea[InicioDeVersion.Length..].Trim();
            }
            else if (linea.StartsWith(InicioDeBiblioteca, StringComparison.Ordinal))
            {
                avisadas.Add($"{linea[InicioDeBiblioteca.Length..].Trim()}/{version}");
            }
        }

        return avisadas;
    }

    private static string EnLaSalida(params string[] partes) => Path.Combine([AppContext.BaseDirectory, .. partes]);
}
