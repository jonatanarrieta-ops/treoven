using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace Ledger.Infrastructure.Documentos;

// Arriba de cada documento: el logo, o las iniciales sobre el color de la paleta, y al lado el nombre del negocio con sus datos.
// Centrado, van debajo. MigraDoc no redondea esquinas: el emblema se dibuja sobre la página ya terminada, en el sitio que el
// encabezado le guarda.
public sealed class EncabezadoDelNegocio(IdentidadEnPdf identidad)
{
    private const double Lado = 40;
    private const double AnchoDelEmblema = Lado + 12;
    private const double AltoDelEmblema = Lado + 6;
    private const double TamanoDelNombre = 13;
    private const double TamanoDeLosDatos = 8.5;

    // Las proporciones del emblema del programa.
    private const double Redondeo = 0.55 * Lado;
    private const double TamanoDeIniciales = 0.4 * Lado;

    // Cada uno en su renglón.
    public IReadOnlyList<string> Datos { get; init; } = [];

    public bool Centrado { get; init; }

    public void Agregar(Section seccion)
    {
        ArgumentNullException.ThrowIfNull(seccion);
        if (Centrado)
        {
            AgregarCentrado(seccion);
            return;
        }

        var tabla = seccion.AddTable();
        tabla.LeftPadding = tabla.RightPadding = 0;
        var anchoDelNombre = AnchoUtil(seccion) - Unit.FromPoint(AnchoDelEmblema);
        tabla.AddColumn(Unit.FromPoint(AnchoDelEmblema));
        tabla.AddColumn(anchoDelNombre);
        var fila = tabla.AddRow();
        fila.HeightRule = RowHeightRule.AtLeast;
        fila.Height = Unit.FromPoint(Lado);
        fila.VerticalAlignment = VerticalAlignment.Center;
        AgregarNombreYDatos(fila[1], anchoDelNombre);
    }

    private void AgregarCentrado(Section seccion)
    {
        var tabla = seccion.AddTable();
        tabla.LeftPadding = tabla.RightPadding = 0;
        tabla.AddColumn(AnchoUtil(seccion)).Format.Alignment = ParagraphAlignment.Center;
        var sitioDelEmblema = tabla.AddRow();
        sitioDelEmblema.HeightRule = RowHeightRule.Exactly;
        sitioDelEmblema.Height = Unit.FromPoint(AltoDelEmblema);
        AgregarNombreYDatos(tabla.AddRow()[0], AnchoUtil(seccion));
    }

    private void AgregarNombreYDatos(Cell celda, Unit ancho)
    {
        var texto = celda.AddParagraph();
        texto.Format.Font.Size = TamanoDelNombre;
        texto.Format.Font.Bold = true;
        texto.AgregarTexto(identidad.Nombre, new XFont(TipografiaDelPdf.Normal, TamanoDelNombre, XFontStyleEx.Bold), ancho);
        foreach (string dato in Datos)
        {
            var renglon = celda.AddParagraph();
            renglon.Format.Font.Size = TamanoDeLosDatos;
            renglon.Format.Font.Color = Colors.DimGray;
            renglon.AgregarTexto(dato, new XFont(TipografiaDelPdf.Normal, TamanoDeLosDatos), ancho);
        }
    }

    public void DibujarEmblema(PdfPage pagina, Section seccion)
    {
        ArgumentNullException.ThrowIfNull(pagina);
        ArgumentNullException.ThrowIfNull(seccion);
        using var lienzo = XGraphics.FromPdfPage(pagina, XGraphicsPdfPageOptions.Append);
        double izquierda = Centrado ? (pagina.Width.Point - Lado) / 2 : seccion.PageSetup.LeftMargin.Point;
        var cuadro = new XRect(izquierda, seccion.PageSetup.TopMargin.Point, Lado, Lado);
        if (identidad.Logo is null)
        {
            lienzo.DrawRoundedRectangle(new XSolidBrush(identidad.Color), cuadro, new XSize(Redondeo, Redondeo));
            lienzo.DrawString(
                identidad.Iniciales,
                new XFont(TipografiaDelPdf.Normal, TamanoDeIniciales, XFontStyleEx.Bold),
                XBrushes.White,
                cuadro,
                XStringFormats.Center);
            return;
        }

        using var imagen = XImage.FromStream(identidad.Logo);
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
