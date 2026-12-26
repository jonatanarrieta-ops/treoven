using System.Globalization;
using System.Text;
using MigraDoc.DocumentObjectModel;
using PdfSharp.Drawing;
using PdfSharp.Fonts;

namespace Ivranoq.Infrastructure.Documentos;

public static class TextoDelPdf
{
    // Los trozos son pequeños para llenar el renglón y caber en la columna más angosta, junto a una cifra de billones.
    private const int LetrasPorTrozo = 4;

    // Las tres variantes de IBM Plex traen los mismos signos, y con mirar una basta.
    private static readonly XFont Muestra = CrearMuestra();

    // MigraDoc no parte una palabra, pero sí pasa de renglón entre un texto y el siguiente. La que no cabe va en trozos.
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

    // Un signo que la letra no tiene, como un emoji, saldría como un cuadro vacío.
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

    private static XGraphics CrearMedida() =>
        XGraphics.CreateMeasureContext(new XSize(1, 1), XGraphicsUnit.Point, XPageDirection.Downwards);
}
