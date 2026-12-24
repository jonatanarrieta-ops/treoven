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
    private const double BajoElEmblema = 6;

    // Centrado, un logo ancho tiene sitio a los lados: en el cuadro saldría diminuto.
    private const double AnchoMaximoCentrado = 120;
    private const double TamanoDelNombre = 13;
    private const double TamanoDeLosDatos = 8.5;

    // Las proporciones del emblema del programa.
    private const double Redondeo = 0.55 * Lado;
    private const double TamanoDeIniciales = 0.4 * Lado;

    // Cada uno en su renglón.
    public IReadOnlyList<string> Datos { get; init; } = [];

    public bool Centrado { get; init; }

    public void Agregar(DocumentElements elementos, Unit ancho)
    {
        ArgumentNullException.ThrowIfNull(elementos);
        var tabla = elementos.AddTable();
        tabla.LeftPadding = tabla.RightPadding = 0;
        if (Centrado)
        {
            LlenarCentrado(tabla, ancho);
            return;
        }

        var anchoDelNombre = ancho - Unit.FromPoint(AnchoDelEmblema);
        tabla.AddColumn(Unit.FromPoint(AnchoDelEmblema));
        tabla.AddColumn(anchoDelNombre);
        var fila = tabla.AddRow();
        fila.HeightRule = RowHeightRule.AtLeast;
        fila.Height = Unit.FromPoint(Lado);
        fila.VerticalAlignment = VerticalAlignment.Center;
        AgregarNombreYDatos(fila[1], anchoDelNombre);
    }

    private void LlenarCentrado(Table tabla, Unit ancho)
    {
        tabla.AddColumn(ancho).Format.Alignment = ParagraphAlignment.Center;
        var sitioDelEmblema = tabla.AddRow();
        sitioDelEmblema.HeightRule = RowHeightRule.Exactly;
        sitioDelEmblema.Height = Unit.FromPoint(MedirEmblema().Height + BajoElEmblema);
        AgregarNombreYDatos(tabla.AddRow()[0], ancho);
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
            renglon.Format.Font.Color = HojaDelPdf.GrisSecundario;
            renglon.AgregarTexto(dato, new XFont(TipografiaDelPdf.Normal, TamanoDeLosDatos), ancho);
        }
    }

    public void DibujarEmblema(PdfPage pagina, Section seccion)
    {
        ArgumentNullException.ThrowIfNull(pagina);
        ArgumentNullException.ThrowIfNull(seccion);
        using var lienzo = XGraphics.FromPdfPage(pagina, XGraphicsPdfPageOptions.Append);
        var emblema = MedirEmblema();

        // Con un encabezado propio, la primera hoja lo lleva ahí y no en el cuerpo.
        var hoja = seccion.PageSetup;
        double arriba = (hoja.DifferentFirstPageHeaderFooter ? hoja.HeaderDistance : hoja.TopMargin).Point;
        var cuadro = Centrado
            ? new XRect((pagina.Width.Point - emblema.Width) / 2, arriba, emblema.Width, emblema.Height)
            : new XRect(
                hoja.LeftMargin.Point + ((Lado - emblema.Width) / 2),
                arriba + ((Lado - emblema.Height) / 2),
                emblema.Width,
                emblema.Height);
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

        lienzo.DrawImage(identidad.Logo, cuadro);
    }

    // Un logo conserva sus proporciones; las iniciales van en el cuadro.
    private XSize MedirEmblema()
    {
        if (identidad.Logo is not { } logo)
        {
            return new XSize(Lado, Lado);
        }

        double escala = Math.Min((Centrado ? AnchoMaximoCentrado : Lado) / logo.PixelWidth, Lado / logo.PixelHeight);
        return new XSize(logo.PixelWidth * escala, logo.PixelHeight * escala);
    }

    public static Unit AnchoUtil(Section seccion)
    {
        ArgumentNullException.ThrowIfNull(seccion);
        var hoja = seccion.PageSetup;
        return hoja.PageWidth - hoja.LeftMargin - hoja.RightMargin;
    }
}
