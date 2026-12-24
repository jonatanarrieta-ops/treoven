using System.IO.Compression;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace Ledger.Infrastructure.Documentos;

// PDFsharp 6.2.4 no termina lo que comprime: le falta el cierre. Casi todos los lectores lo perdonan, pero el de Windows deja a
// veces la hoja en blanco o sin algunos textos. Las tipografías solo existen al guardar: por eso se guarda, se lee y se corrige.
internal static class CompresionDelPdf
{
    private const string Comprimido = "/FlateDecode";

    public static void Guardar(PdfDocument pdf, Stream destino)
    {
        using var borrador = new MemoryStream();
        pdf.Save(borrador, closeStream: false);
        borrador.Position = 0;
        using var corregido = PdfReader.Open(borrador, PdfDocumentOpenMode.Modify);
        foreach (var objeto in corregido.Internals.GetAllObjects().OfType<PdfDictionary>())
        {
            if (objeto.Stream is { } datos && objeto.Elements.GetName("/Filter") == Comprimido)
            {
                byte[] completos = Comprimir(datos.UnfilteredValue);
                datos.Value = completos;
                objeto.Elements.SetInteger("/Length", completos.Length);
            }
        }

        corregido.Save(destino, closeStream: false);
    }

    private static byte[] Comprimir(byte[] datos)
    {
        using var salida = new MemoryStream();
        using (var compresor = new ZLibStream(salida, CompressionLevel.Optimal))
        {
            compresor.Write(datos);
        }

        return salida.ToArray();
    }
}
