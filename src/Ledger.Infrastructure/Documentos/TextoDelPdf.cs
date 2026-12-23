using MigraDoc.DocumentObjectModel;

namespace Ledger.Infrastructure.Documentos;

public static class TextoDelPdf
{
    // Las palabras de verdad caben en un renglón: solo se parten las más largas que esto, y en trozos pequeños para llenarlo.
    private const int PalabraLarga = 24;
    private const int LetrasPorTrozo = 8;

    // MigraDoc pasa al otro renglón entre un texto y el siguiente, pero no parte una palabra: una interminable se saldría del papel.
    public static void AgregarTexto(this Paragraph parrafo, string texto)
    {
        ArgumentNullException.ThrowIfNull(parrafo);
        ArgumentNullException.ThrowIfNull(texto);
        string separador = string.Empty;
        foreach (string palabra in texto.Split(' '))
        {
            parrafo.AddText(separador);
            foreach (char[] parte in palabra.Chunk(palabra.Length > PalabraLarga ? LetrasPorTrozo : PalabraLarga))
            {
                parrafo.AddText(new string(parte));
            }

            separador = " ";
        }
    }
}
