using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using PdfSharp.Pdf;

namespace Ledger.Infrastructure.Tests.Documentos;

// Una tipografía dentro de un PDF. Las letras corrientes van tal cual; un signo como el menos, con el número de su dibujo y una
// tabla que dice cuál letra es. Los anchos, en milésimas del tamaño.
internal sealed partial class FuenteLeida
{
    // El que da el formato PDF a un dibujo sin ancho propio: el del cuadro de una letra que la tipografía no tiene.
    private const double AnchoPorDefecto = 1000;

    private readonly Dictionary<int, string> _letras = [];
    private readonly Dictionary<int, double> _anchos = [];

    public FuenteLeida(PdfDictionary fuente)
    {
        var interior = fuente.Elements.GetArray("/DescendantFonts")?.Elements.GetDictionary(0) ?? fuente;
        Nombre = fuente.Elements.GetName("/BaseFont");
        Incrustada = interior.Elements.GetDictionary("/FontDescriptor")?.Elements.GetDictionary("/FontFile2") is not null;
        if (fuente.Elements.GetDictionary("/ToUnicode") is { } tabla)
        {
            foreach (Match r in Rango().Matches(Encoding.Latin1.GetString(tabla.Stream!.UnfilteredValue)))
            {
                _letras[Hex(r.Groups[1].Value)] = string.Concat(r.Groups[2].Value.Chunk(4).Select(c => (char)Hex(new string(c))));
            }
        }

        if (fuente.Elements.GetArray("/Widths") is { } anchos)
        {
            int primera = fuente.Elements.GetInteger("/FirstChar");
            Anotar(primera, anchos);
        }
        else if (interior.Elements.GetArray("/W") is { } porDibujo)
        {
            for (int i = 0; i + 1 < porDibujo.Elements.Count; i += 2)
            {
                Anotar(porDibujo.Elements.GetInteger(i), porDibujo.Elements.GetArray(i + 1)!);
            }
        }
    }

    public string Nombre { get; }

    public bool Incrustada { get; }

    public (string Texto, double Ancho) LeerLetras(string letras) => (letras, letras.Sum(c => _anchos[c]));

    public (string Texto, double Ancho) LeerDibujos(string hex)
    {
        int[] dibujos = [.. hex.Chunk(4).Select(c => Hex(new string(c)))];
        return (string.Concat(dibujos.Select(d => _letras.GetValueOrDefault(d, "?"))), dibujos.Sum(d => _anchos.GetValueOrDefault(d, AnchoPorDefecto)));
    }

    private void Anotar(int primera, PdfArray anchos)
    {
        for (int i = 0; i < anchos.Elements.Count; i++)
        {
            _anchos[primera + i] = anchos.Elements.GetReal(i);
        }
    }

    private static int Hex(string texto) => int.Parse(texto, NumberStyles.HexNumber, CultureInfo.InvariantCulture);

    [GeneratedRegex("<([0-9A-Fa-f]{4})><[0-9A-Fa-f]{4}><([0-9A-Fa-f]+)>")]
    private static partial Regex Rango();
}
