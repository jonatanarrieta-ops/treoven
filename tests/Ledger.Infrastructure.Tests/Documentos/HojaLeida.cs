using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using PdfSharp.Pdf;

namespace Ledger.Infrastructure.Tests.Documentos;

// Un texto y su sitio en la hoja, en puntos y desde abajo a la izquierda. Y es la línea sobre la que se apoyan las letras.
internal sealed record TextoEscrito(string Texto, double X, double Y, double Ancho, double Tamano, string Color)
{
    public double Derecha => X + Ancho;

    // Lo que ocupan las letras, sin los bordes que solo usan las tildes y las colas: dos renglones seguidos no se tocan.
    private double Arriba => Y + (0.7 * Tamano);

    public bool Tapa(TextoEscrito otro) =>
        X < otro.Derecha - 0.5 && otro.X < Derecha - 0.5 && Y < otro.Arriba && otro.Y < Arriba;
}

// Desde abajo a la izquierda, en puntos.
internal sealed record ImagenDibujada(double X, double Y, double Ancho, double Alto);

// Lo que dice de verdad una hoja de un PDF ya escrito.
internal sealed partial class HojaLeida
{
    public HojaLeida(PdfPage pagina)
    {
        (Ancho, Alto) = (pagina.Width.Point, pagina.Height.Point);
        var recursos = pagina.Elements.GetDictionary("/Resources").ShouldNotBeNull();
        Imagenes = recursos.Elements.GetDictionary("/XObject")?.Elements.Count ?? 0;
        var origen = recursos.Elements.GetDictionary("/Font").ShouldNotBeNull();
        var fuentes = origen.Elements.Keys.ToDictionary(clave => clave, clave => new FuenteLeida(origen.Elements.GetDictionary(clave)!));
        Fuentes = [.. fuentes.Values];
        Dibujo = string.Join('\n', Enumerable.Range(0, pagina.Contents.Elements.Count)
            .Select(i => Encoding.Latin1.GetString(pagina.Contents.Elements.GetDictionary(i)!.Stream!.UnfilteredValue)));
        Textos = [.. LeerTextos(Dibujo, fuentes)];
    }

    public double Ancho { get; }

    public double Alto { get; }

    public int Imagenes { get; }

    public IReadOnlyList<ImagenDibujada> Dibujadas =>
    [
        .. Imagen().Matches(Dibujo).Select(m => new ImagenDibujada(
            Numero(m.Groups["x"]), Numero(m.Groups["y"]), Numero(m.Groups["ancho"]), Numero(m.Groups["alto"]))),
    ];

    public IReadOnlyList<FuenteLeida> Fuentes { get; }

    public string Dibujo { get; }

    // En el orden en que se dibujaron: por lo general, cada uno es una palabra.
    public IReadOnlyList<TextoEscrito> Textos { get; }

    // Todo seguido y sin espacios, como se lee: de arriba abajo y de izquierda a derecha.
    public string EnOrdenDeLectura => PdfLeido.SinEspacios(string.Concat(
        Textos.OrderByDescending(t => Math.Round(t.Y)).ThenBy(t => t.X).Select(t => t.Texto)));

    private static IEnumerable<TextoEscrito> LeerTextos(string dibujo, Dictionary<string, FuenteLeida> fuentes)
    {
        FuenteLeida? fuente = null;
        var (x, y, tamano) = (0d, 0d, 0d);
        string color = string.Empty;
        foreach (Match paso in Paso().Matches(dibujo))
        {
            if (paso.Groups["empieza"].Success)
            {
                (x, y) = (0, 0);
            }
            else if (paso.Groups["fuente"].Success)
            {
                (fuente, tamano) = (fuentes[paso.Groups["fuente"].Value], Numero(paso.Groups["tamano"]));
            }
            else if (paso.Groups["color"].Success)
            {
                color = paso.Groups["color"].Value;
            }
            else if (paso.Groups["dx"].Success)
            {
                (x, y) = (x + Numero(paso.Groups["dx"]), y + Numero(paso.Groups["dy"]));
            }
            else
            {
                var (texto, ancho) = paso.Groups["dibujos"].Success
                    ? fuente!.LeerDibujos(paso.Groups["dibujos"].Value)
                    : fuente!.LeerLetras(Escape().Replace(paso.Groups["letras"].Value, "$1"));
                yield return new TextoEscrito(texto, x, y, ancho * tamano / 1000, tamano, color);
            }
        }
    }

    private static double Numero(Group grupo) => double.Parse(grupo.Value, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"(?<empieza>\bBT\b)|(?<fuente>/\S+) (?<tamano>\S+) Tf|(?<dx>\S+) (?<dy>\S+) Td|(?<color>\S+ \S+ \S+) rg\b"
        + @"|<(?<dibujos>[0-9A-Fa-f]+)>\s*Tj|\((?<letras>(?:\\.|[^\\)])*)\)\s*Tj")]
    private static partial Regex Paso();

    [GeneratedRegex(@"(?<ancho>\S+) 0 0 (?<alto>\S+) (?<x>\S+) (?<y>\S+) cm /\S+ Do")]
    private static partial Regex Imagen();

    [GeneratedRegex(@"\\(.)")]
    private static partial Regex Escape();
}
