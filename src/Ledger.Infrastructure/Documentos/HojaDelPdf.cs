using MigraDoc.DocumentObjectModel;
using MigraDoc.Rendering;

namespace Ledger.Infrastructure.Documentos;

// Lo que comparten todos los documentos: la tipografía del programa, la media carta y cómo se escriben.
public static class HojaDelPdf
{
    // El gris de los datos que acompañan: más oscuro que el de las cuentas de un recibo anulado.
    public static readonly Color GrisSecundario = new(68, 68, 68);

    public static Document CrearDocumento(string titulo, double tamanoDeLetra)
    {
        TipografiaDelPdf.Registrar();
        var documento = new Document { Info = { Title = titulo } };
        var letra = documento.Styles[StyleNames.Normal]!.Font;
        letra.Name = TipografiaDelPdf.Normal;
        letra.Size = tamanoDeLetra;
        return documento;
    }

    public static void PrepararMediaCarta(PageSetup hoja)
    {
        ArgumentNullException.ThrowIfNull(hoja);
        hoja.PageWidth = Unit.FromInch(5.5);
        hoja.PageHeight = Unit.FromInch(8.5);
        hoja.LeftMargin = hoja.RightMargin = hoja.TopMargin = hoja.BottomMargin = Unit.FromMillimeter(14);
    }

    // Con el emblema del negocio en la primera página.
    public static void Escribir(Document documento, EncabezadoDelNegocio encabezado, Stream destino)
    {
        ArgumentNullException.ThrowIfNull(documento);
        ArgumentNullException.ThrowIfNull(encabezado);
        var dibujante = new PdfDocumentRenderer { Document = documento };
        dibujante.RenderDocument();
        using var pdf = dibujante.PdfDocument;
        encabezado.DibujarEmblema(pdf.Pages[0], documento.LastSection);
        CompresionDelPdf.Guardar(pdf, destino);
    }
}
