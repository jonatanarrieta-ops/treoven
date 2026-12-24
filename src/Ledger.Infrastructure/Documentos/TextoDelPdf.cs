using System.Globalization;
using System.Text;
using MigraDoc.DocumentObjectModel;
using PdfSharp.Drawing;
using PdfSharp.Fonts;

namespace Ledger.Infrastructure.Documentos;

public static class TextoDelPdf
{
    // Pequeños, para llenar el renglón y caber en la columna más angosta, la que queda junto a una cifra de billones.
    private const int LetrasPorTrozo = 4;

    // Las tres de IBM Plex traen los mismos signos: con una se sabe de todas.
    private static readonly XFont Muestra = CrearMuestra();

    // MigraDoc pasa al otro renglón entre un texto y el siguiente, pero no parte una palabra: la que no cabe en uno se saldría del
    // papel. Se mide con la letra con que se va a escribir. Lo que no se puede dibujar queda por fuera.
    public static void AgregarTexto(this Paragraph parrafo, string texto, XFont letra, Unit ancho)
    {
        ArgumentNullException.ThrowIfNull(parrafo);
        ArgumentNullException.ThrowIfNull(texto);
        using var medida = CrearMedida();
        string separador = string.Empty;
        foreach (string palabra in (Dibujable(texto) ?? string.Empty).Split(' '))
        {
            parrafo.AddText(separador);
            foreach (char[] parte in palabra.Chunk(medida.MeasureString(palabra, letra).Width > ancho.Point ? LetrasPorTrozo : int.MaxValue))
            {
                parrafo.AddText(new string(parte));
            }

            separador = " ";
        }
    }

    // El texto sin lo que la letra no tiene, como un emoji: saldría un cuadro vacío. También se va el espacio que ese signo deja de
    // más. Nulo si no queda nada que leer.
    public static string? Dibujable(string? texto)
    {
        var limpio = new StringBuilder();
        bool falta = false;
        foreach (string signo in SignosDe(texto ?? string.Empty))
        {
            string queda = LoDibujable(signo);
            bool sobra = falta && string.IsNullOrWhiteSpace(queda) && (limpio.Length == 0 || char.IsWhiteSpace(limpio[^1]));
            if (queda.Length == 0 || sobra)
            {
                falta = true;
                continue;
            }

            falta = false;
            limpio.Append(queda);
        }

        string resultado = falta ? limpio.ToString().TrimEnd() : limpio.ToString();
        return string.IsNullOrWhiteSpace(resultado) ? null : resultado;
    }

    public static double Medir(string texto, XFont letra)
    {
        using var medida = CrearMedida();
        return medida.MeasureString(texto, letra).Width;
    }

    // De a uno como se ven: una letra con su tilde, o un emoji hecho de varios.
    private static IEnumerable<string> SignosDe(string texto)
    {
        var signos = StringInfo.GetTextElementEnumerator(texto);
        while (signos.MoveNext())
        {
            yield return signos.GetTextElement();
        }
    }

    private static string LoDibujable(string signo)
    {
        var primero = signo.EnumerateRunes().First();
        if (Rune.IsWhiteSpace(primero))
        {
            return Rune.IsControl(primero) || SeDibuja(primero) ? signo : " ";
        }

        return SeDibuja(primero) ? string.Concat(signo.Normalize().EnumerateRunes().Where(SeDibuja)) : string.Empty;
    }

    // La letra también trae el rombo de "no se pudo leer" y signos que no se ven, como el que une los emojis.
    private static bool SeDibuja(Rune signo) =>
        signo != Rune.ReplacementChar
        && Rune.GetUnicodeCategory(signo) != UnicodeCategory.Format
        && GlyphHelper.GlyphIndexFromCodePoint(signo.Value, Muestra) != 0;

    private static XFont CrearMuestra()
    {
        TipografiaDelPdf.Registrar();
        return new XFont(TipografiaDelPdf.Normal, 10);
    }

    // El tamaño del lienzo no cambia lo que mide un texto.
    private static XGraphics CrearMedida() =>
        XGraphics.CreateMeasureContext(new XSize(1, 1), XGraphicsUnit.Point, XPageDirection.Downwards);
}
