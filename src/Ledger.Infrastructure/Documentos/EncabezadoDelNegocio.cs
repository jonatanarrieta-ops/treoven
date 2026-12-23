using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace Ledger.Infrastructure.Documentos;

// Arriba de cada documento: el logo, o las iniciales sobre el color de la paleta, y al lado el nombre del negocio. MigraDoc no
// redondea esquinas: el emblema se dibuja sobre la página ya terminada, en el sitio que el encabezado le guarda.
public sealed class EncabezadoDelNegocio(string nombre, string iniciales, XColor color, Stream? logo)
{
    private const double Lado = 40;
    private const double AnchoDelEmblema = Lado + 12;
    private const double TamanoDelNombre = 13;

    // Las proporciones del emblema del programa.
    private const double Redondeo = 0.55 * Lado;
    private const double TamanoDeIniciales = 0.4 * Lado;

    public void Agregar(Section seccion)
    {
        ArgumentNullException.ThrowIfNull(seccion);
        var tabla = seccion.AddTable();
        tabla.LeftPadding = tabla.RightPadding = 0;
        var anchoDelNombre = AnchoUtil(seccion) - Unit.FromPoint(AnchoDelEmblema);
        tabla.AddColumn(Unit.FromPoint(AnchoDelEmblema));
        tabla.AddColumn(anchoDelNombre);
        var fila = tabla.AddRow();
        fila.HeightRule = RowHeightRule.AtLeast;
        fila.Height = Unit.FromPoint(Lado);
        fila.VerticalAlignment = VerticalAlignment.Center;
        var texto = fila[1].AddParagraph();
        texto.Format.Font.Size = TamanoDelNombre;
        texto.Format.Font.Bold = true;
        texto.AgregarTexto(nombre, new XFont(TipografiaDelPdf.Normal, TamanoDelNombre, XFontStyleEx.Bold), anchoDelNombre);
    }

    public void DibujarEmblema(PdfPage pagina, Section seccion)
    {
        ArgumentNullException.ThrowIfNull(seccion);
        using var lienzo = XGraphics.FromPdfPage(pagina, XGraphicsPdfPageOptions.Append);
        var cuadro = new XRect(seccion.PageSetup.LeftMargin.Point, seccion.PageSetup.TopMargin.Point, Lado, Lado);
        if (logo is null)
        {
            lienzo.DrawRoundedRectangle(new XSolidBrush(color), cuadro, new XSize(Redondeo, Redondeo));
            lienzo.DrawString(
                iniciales,
                new XFont(TipografiaDelPdf.Normal, TamanoDeIniciales, XFontStyleEx.Bold),
                XBrushes.White,
                cuadro,
                XStringFormats.Center);
            return;
        }

        using var imagen = XImage.FromStream(logo);
        double escala = Lado / Math.Max(imagen.PixelWidth, imagen.PixelHeight);
        var (ancho, alto) = (imagen.PixelWidth * escala, imagen.PixelHeight * escala);
        lienzo.DrawImage(imagen, cuadro.X + ((Lado - ancho) / 2), cuadro.Y + ((Lado - alto) / 2), ancho, alto);
    }

    public static Unit AnchoUtil(Section seccion)
    {
        ArgumentNullException.ThrowIfNull(seccion);
        var hoja = seccion.PageSetup;
        return hoja.PageWidth - hoja.LeftMargin - hoja.RightMargin;
    }
}
