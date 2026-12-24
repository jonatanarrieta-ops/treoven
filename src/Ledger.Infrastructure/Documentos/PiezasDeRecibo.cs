using Ledger.Application.Ventas;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Drawing;

namespace Ledger.Infrastructure.Documentos;

// Los tamaños de letra de un formato, en puntos.
internal sealed record TamanosDeRecibo(double Normal, double Pequeno, double Principal, double Deuda);

// Lo que se dibuja igual en los dos formatos, a todo el ancho de la hoja. En un recibo anulado las cuentas van en gris.
internal sealed class PiezasDeRecibo(DocumentElements elementos, double ancho, TamanosDeRecibo tamanos, bool anulado = false)
{
    private const double EntreNombreYValor = 9;

    public static readonly Color Secundario = Colors.DimGray;

    public Color Tinta => anulado ? Secundario : Colors.Black;

    // Hasta dónde llega lo dibujado en la primera página, desde el borde de arriba.
    public static double MedirAlto(Document documento)
    {
        var medidor = new DocumentRenderer(documento);
        medidor.PrepareDocument();
        return medidor.GetRenderInfoFromPage(1)!.Max(i => (i.LayoutInfo.ContentArea.Y + i.LayoutInfo.ContentArea.Height).Point);
    }

    public static XFont Letra(double tamano, bool negrilla = false) =>
        new(TipografiaDelPdf.Normal, tamano, negrilla ? XFontStyleEx.Bold : XFontStyleEx.Regular);

    public static XFont LetraMedia(double tamano) => new(TipografiaDelPdf.Media, tamano);

    public static Paragraph Escribir(Paragraph parrafo, string texto, XFont letra, double ancho)
    {
        parrafo.Format.Font.Name = letra.FontFamily.Name;
        parrafo.Format.Font.Size = letra.Size;
        parrafo.Format.Font.Bold = letra.Bold;
        parrafo.AgregarTexto(texto, letra, ancho);
        return parrafo;
    }

    public void AgregarAnulacion(AnulacionDeRecibo anulacion)
    {
        const double Relleno = 9;
        const double Borde = 1.5;
        AgregarEspacio(10);
        var tabla = elementos.AddTable();
        tabla.LeftPadding = tabla.RightPadding = Relleno;

        // Sin esto, MigraDoc corre la tabla a la izquierda lo que mide el relleno.
        tabla.Rows.LeftIndent = 0;
        tabla.TopPadding = tabla.BottomPadding = 6;
        tabla.Borders.Width = Borde;
        tabla.Borders.Color = Colors.Firebrick;
        double anchoDelRecuadro = ancho - Borde;
        tabla.AddColumn(anchoDelRecuadro);
        var celda = tabla.AddRow()[0];
        celda.Format.Font.Color = Colors.Firebrick;
        double libre = anchoDelRecuadro - (2 * Relleno);
        Escribir(celda.AddParagraph(), "ANULADO", Letra(tamanos.Principal, negrilla: true), libre);
        Escribir(celda.AddParagraph(), ReciboEnTexto.Anulacion(anulacion), Letra(tamanos.Normal), libre);
    }

    // Pegadas a la derecha, en un bloque de este ancho.
    public void AgregarCuentas(Recibo recibo, double anchoDelBloque)
    {
        foreach (var cuenta in ReciboEnTexto.Cuentas(recibo))
        {
            AgregarCuenta(cuenta, anchoDelBloque);
            if (cuenta.Nota is { } nota)
            {
                var parrafo = Escribir(elementos.AddParagraph(), nota, Letra(tamanos.Pequeno), anchoDelBloque);
                parrafo.Format.LeftIndent = ancho - anchoDelBloque;
                parrafo.Format.Font.Color = Secundario;
            }
        }
    }

    // Cada renglón es su propia tabla: así el nombre usa todo lo que su cifra le deja.
    public Row AgregarRenglon(
        string nombre, string valor, XFont letraDelNombre, XFont letraDelValor, double anchoDelBloque, string? detalle = null)
    {
        double anchoDelValor = valor.Length == 0 ? 0 : TextoDelPdf.Medir(valor, letraDelValor) + EntreNombreYValor;
        double anchoDelNombre = anchoDelBloque - anchoDelValor;
        var tabla = elementos.AddTable();
        tabla.LeftPadding = tabla.RightPadding = 0;
        tabla.Rows.LeftIndent = ancho - anchoDelBloque;
        tabla.AddColumn(anchoDelNombre);
        if (valor.Length > 0)
        {
            tabla.AddColumn(anchoDelValor).Format.Alignment = ParagraphAlignment.Right;
        }

        var fila = tabla.AddRow();
        fila.Format.Font.Color = Tinta;
        Escribir(fila[0].AddParagraph(), nombre, letraDelNombre, anchoDelNombre);
        if (detalle is not null)
        {
            Escribir(fila[0].AddParagraph(), detalle, Letra(tamanos.Pequeno), anchoDelNombre).Format.Font.Color = Secundario;
        }

        if (valor.Length > 0)
        {
            Escribir(fila[1].AddParagraph(), valor, letraDelValor, anchoDelValor);
        }

        return fila;
    }

    public void AgregarPie(string? mensaje, ParagraphAlignment alineacion)
    {
        if (mensaje is not null)
        {
            var gracias = Escribir(elementos.AddParagraph(), mensaje, LetraMedia(tamanos.Normal), ancho);
            gracias.Format.Alignment = alineacion;
            gracias.Format.SpaceAfter = 4;
        }

        var aviso = Escribir(elementos.AddParagraph(), ReciboEnTexto.NoEsFactura, Letra(tamanos.Pequeno), ancho);
        aviso.Format.Alignment = alineacion;
        aviso.Format.Font.Color = Secundario;
    }

    private void AgregarCuenta(CuentaDelRecibo cuenta, double anchoDelBloque)
    {
        if (cuenta.Tipo == TipoDeCuenta.Deuda)
        {
            AgregarEspacio(5);
        }

        var (tamano, resaltada, arriba, abajo) = cuenta.Tipo switch
        {
            TipoDeCuenta.Principal => (tamanos.Principal, true, 8, 3.5),
            TipoDeCuenta.Pago => (tamanos.Normal, false, 2.25, 2.25),
            TipoDeCuenta.Deuda => (tamanos.Deuda, true, 6.5, 3),
            _ => (tamanos.Normal, false, 5.25, 5.25),
        };
        var fila = AgregarRenglon(
            cuenta.Nombre, cuenta.Valor, Letra(tamano, resaltada), Letra(tamano, negrilla: true), anchoDelBloque);
        (fila.TopPadding, fila.BottomPadding) = (arriba, abajo);
        if (cuenta.Tipo == TipoDeCuenta.Deuda)
        {
            fila.Borders.Top.Width = 0.75;
        }
        else if (cuenta.Tipo == TipoDeCuenta.Corriente)
        {
            Separar(fila);
        }
    }

    public static void Separar(Row fila)
    {
        fila.Borders.Bottom.Width = 0.5;
        fila.Borders.Bottom.Color = Colors.LightGray;
    }

    // Una tabla no tiene margen de arriba: el espacio va antes, en un párrafo vacío.
    public void AgregarEspacio(double alto)
    {
        var espacio = elementos.AddParagraph();
        espacio.Format.LineSpacingRule = LineSpacingRule.Exactly;
        espacio.Format.LineSpacing = alto;
    }
}
