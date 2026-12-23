using MigraDoc.DocumentObjectModel;
using PdfSharp.Drawing;

namespace Ledger.Infrastructure.Documentos;

public static class TextoDelPdf
{
    // Pequeños, para llenar el renglón.
    private const int LetrasPorTrozo = 8;

    // MigraDoc pasa al otro renglón entre un texto y el siguiente, pero no parte una palabra: la que no cabe en uno se saldría del
    // papel. Se mide con la letra con que se va a escribir.
    public static void AgregarTexto(this Paragraph parrafo, string texto, XFont letra, Unit ancho)
    {
        ArgumentNullException.ThrowIfNull(parrafo);
        ArgumentNullException.ThrowIfNull(texto);
        using var medida = XGraphics.CreateMeasureContext(
            new XSize(ancho.Point, ancho.Point), XGraphicsUnit.Point, XPageDirection.Downwards);
        string separador = string.Empty;
        foreach (string palabra in texto.Split(' '))
        {
            parrafo.AddText(separador);
            foreach (char[] parte in palabra.Chunk(medida.MeasureString(palabra, letra).Width > ancho.Point ? LetrasPorTrozo : int.MaxValue))
            {
                parrafo.AddText(new string(parte));
            }

            separador = " ";
        }
    }
}
