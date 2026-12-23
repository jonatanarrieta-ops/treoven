using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace Ledger.Infrastructure.Tests.Documentos;

// Lo que dice de verdad un PDF ya escrito: sus textos, tipografías, imágenes y dibujos.
internal sealed partial class PdfLeido
{
    private PdfLeido(PdfDocument pdf)
    {
        Paginas = pdf.PageCount;
        var pagina = pdf.Pages[0];
        (Ancho, Alto) = (pagina.Width.Millimeter, pagina.Height.Millimeter);
        var recursos = pagina.Elements.GetDictionary("/Resources").ShouldNotBeNull();
        Imagenes = recursos.Elements.GetDictionary("/XObject")?.Elements.Count ?? 0;
        var fuentes = Diccionarios(recursos.Elements.GetDictionary("/Font").ShouldNotBeNull());
        Fuentes = [.. fuentes.Values.Select(LeerFuente)];
        var letras = fuentes.ToDictionary(f => f.Key, f => LeerLetras(f.Value));
        Dibujo = string.Join('\n', Enumerable.Range(0, pagina.Contents.Elements.Count)
            .Select(i => Encoding.Latin1.GetString(pagina.Contents.Elements.GetDictionary(i)!.Stream!.UnfilteredValue)));
        Trozos = [.. LeerTrozos(Dibujo, letras)];
    }

    public int Paginas { get; }

    public double Ancho { get; }

    public double Alto { get; }

    public int Imagenes { get; }

    public IReadOnlyList<(string Nombre, bool Incrustada)> Fuentes { get; }

    // Cada texto como se dibujó: por lo general, una palabra.
    public IReadOnlyList<string> Trozos { get; }

    // Todo seguido y sin espacios: dónde se parte un renglón no cambia lo que dice.
    public string Texto => SinEspacios(string.Concat(Trozos));

    public string Dibujo { get; }

    public static PdfLeido Abrir(string ruta)
    {
        using var pdf = PdfReader.Open(ruta, PdfDocumentOpenMode.Import);
        return new PdfLeido(pdf);
    }

    public static string SinEspacios(string texto) => string.Concat(texto.Where(c => !char.IsWhiteSpace(c)));

    private static Dictionary<string, PdfDictionary> Diccionarios(PdfDictionary origen) =>
        origen.Elements.Keys.ToDictionary(clave => clave, clave => origen.Elements.GetDictionary(clave)!);

    private static (string Nombre, bool Incrustada) LeerFuente(PdfDictionary fuente)
    {
        var interior = fuente.Elements.GetArray("/DescendantFonts")?.Elements.GetDictionary(0) ?? fuente;
        return (fuente.Elements.GetName("/BaseFont"),
            interior.Elements.GetDictionary("/FontDescriptor")?.Elements.GetDictionary("/FontFile2") is not null);
    }

    // De cada número de dibujo de la tipografía, su letra. Nulo si el PDF escribe las letras tal cual: así van las corrientes, y
    // solo un signo como el menos necesita la tabla.
    private static Dictionary<int, string>? LeerLetras(PdfDictionary fuente) =>
        fuente.Elements.GetDictionary("/ToUnicode") is { } tabla
            ? Rango().Matches(Encoding.Latin1.GetString(tabla.Stream!.UnfilteredValue))
                .ToDictionary(r => Hex(r.Groups[1].Value), r => Letra(r.Groups[2].Value))
            : null;

    private static IEnumerable<string> LeerTrozos(string dibujo, Dictionary<string, Dictionary<int, string>?> letras)
    {
        string actual = string.Empty;
        foreach (Match paso in FuenteOTexto().Matches(dibujo))
        {
            if (paso.Groups["fuente"].Success)
            {
                actual = paso.Groups["fuente"].Value;
            }
            else if (paso.Groups["dibujos"].Success)
            {
                yield return string.Concat(paso.Groups["dibujos"].Value.Chunk(4)
                    .Select(c => letras[actual]!.GetValueOrDefault(Hex(new string(c)), "?")));
            }
            else
            {
                yield return Escape().Replace(paso.Groups["letras"].Value, "$1");
            }
        }
    }

    private static int Hex(string texto) => int.Parse(texto, NumberStyles.HexNumber, CultureInfo.InvariantCulture);

    private static string Letra(string hex) => string.Concat(hex.Chunk(4).Select(c => (char)Hex(new string(c))));

    [GeneratedRegex("<([0-9A-Fa-f]{4})><[0-9A-Fa-f]{4}><([0-9A-Fa-f]+)>")]
    private static partial Regex Rango();

    [GeneratedRegex(@"(?<fuente>/\S+) \S+ Tf|<(?<dibujos>[0-9A-Fa-f]+)>\s*Tj|\((?<letras>(?:\\.|[^\\)])*)\)\s*Tj")]
    private static partial Regex FuenteOTexto();

    [GeneratedRegex(@"\\(.)")]
    private static partial Regex Escape();
}
