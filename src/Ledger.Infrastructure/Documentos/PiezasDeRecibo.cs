using Ledger.Application.Ventas;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Drawing;

namespace Ledger.Infrastructure.Documentos;

// Los tamaños de letra de un formato, en puntos.
internal sealed record TamanosDeRecibo(double Normal, double Pequeno, double Principal, double Deuda);

// Lo que se dibuja igual en los dos formatos, a todo el ancho de la hoja. En un recibo anulado las cuentas y sus notas van en gris.
internal sealed class PiezasDeRecibo(DocumentElements elementos, double ancho, TamanosDeRecibo tamanos, bool anulado = false)
{
    public const double EntreNombreYValor = 9;

    public Color Tinta => anulado ? Colors.DimGray : Colors.Black;

    // Lo que aclara un renglón: nunca más oscuro que él.
    public Color TintaDeLaNota => anulado ? Tinta : HojaDelPdf.GrisSecundario;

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

    // Pegadas a la derecha, en un bloque de este ancho y siempre en una sola hoja: MigraDoc solo mantiene juntas las filas de una
    // misma tabla. Las columnas son los cortes de todos los renglones, para que cada nombre use lo que su cifra le deja.
    public void AgregarCuentas(Recibo recibo, double anchoDelBloque)
    {
        var cuentas = ReciboEnTexto.Cuentas(recibo)
            .Select(c => (Cuenta: c, Estilo: EstiloDe(c.Tipo), Corte: anchoDelBloque - MedirValor(c)))
            .ToList();
        double[] cortes = [.. cuentas.Select(c => c.Corte).Append(anchoDelBloque).Distinct().Order()];

        var tabla = elementos.AddTable();
        tabla.LeftPadding = tabla.RightPadding = 0;
        tabla.Rows.LeftIndent = ancho - anchoDelBloque;
        double anterior = 0;
        foreach (double corte in cortes)
        {
            tabla.AddColumn(corte - anterior);
            anterior = corte;
        }

        foreach (var (cuenta, estilo, corte) in cuentas)
        {
            AgregarCuenta(tabla, cuenta, estilo, corte, Array.IndexOf(cortes, corte));
            if (cuenta.Nota is { } nota)
            {
                Escribir(Unir(tabla.AddRow(), 0).AddParagraph(), nota, Letra(tamanos.Pequeno), anchoDelBloque)
                    .Format.Font.Color = TintaDeLaNota;
            }
        }

        tabla.Rows[0].KeepWith = tabla.Rows.Count - 1;
    }

    public void AgregarPie(string? mensaje, ParagraphAlignment alineacion)
    {
        if (TextoDelPdf.Dibujable(mensaje) is { } texto)
        {
            var gracias = Escribir(elementos.AddParagraph(), texto, LetraMedia(tamanos.Normal), ancho);
            gracias.Format.Alignment = alineacion;
            gracias.Format.SpaceAfter = 4;
        }

        var aviso = Escribir(elementos.AddParagraph(), ReciboEnTexto.NoEsFactura, Letra(tamanos.Pequeno), ancho);
        aviso.Format.Alignment = alineacion;
        aviso.Format.Font.Color = HojaDelPdf.GrisSecundario;
    }

    private double MedirValor(CuentaDelRecibo cuenta) => cuenta.Valor.Length == 0
        ? 0
        : TextoDelPdf.Medir(cuenta.Valor, Letra(EstiloDe(cuenta.Tipo).Tamano, negrilla: true)) + EntreNombreYValor;

    private (double Tamano, bool Resaltada, double Arriba, double Abajo) EstiloDe(TipoDeCuenta tipo) => tipo switch
    {
        TipoDeCuenta.Principal => (tamanos.Principal, true, 8, 3.5),
        TipoDeCuenta.Pago => (tamanos.Normal, false, 2.25, 2.25),
        TipoDeCuenta.Deuda => (tamanos.Deuda, true, 6.5, 3),
        _ => (tamanos.Normal, false, 5.25, 5.25),
    };

    private void AgregarCuenta(
        Table tabla,
        CuentaDelRecibo cuenta,
        (double Tamano, bool Resaltada, double Arriba, double Abajo) estilo,
        double anchoDelNombre,
        int columnaDelCorte)
    {
        if (cuenta.Tipo == TipoDeCuenta.Deuda)
        {
            var espacio = tabla.AddRow();
            espacio.HeightRule = RowHeightRule.Exactly;
            espacio.Height = 5;
        }

        var fila = tabla.AddRow();
        fila.Format.Font.Color = Tinta;
        (fila.TopPadding, fila.BottomPadding) = (estilo.Arriba, estilo.Abajo);
        fila[0].MergeRight = columnaDelCorte;
        Escribir(fila[0].AddParagraph(), cuenta.Nombre, Letra(estilo.Tamano, estilo.Resaltada), anchoDelNombre);
        if (cuenta.Valor.Length > 0)
        {
            var valor = Unir(fila, columnaDelCorte + 1).AddParagraph();
            valor.Format.Alignment = ParagraphAlignment.Right;
            Escribir(valor, cuenta.Valor, Letra(estilo.Tamano, negrilla: true), MedirValor(cuenta));
        }

        if (cuenta.Tipo == TipoDeCuenta.Deuda)
        {
            fila.Borders.Top.Width = 0.75;
        }
        else if (cuenta.Tipo == TipoDeCuenta.Corriente)
        {
            Separar(fila);
        }
    }

    // Una sola celda desde esa columna hasta el final.
    private static Cell Unir(Row fila, int desde)
    {
        var celda = fila[desde];
        celda.MergeRight = fila.Table!.Columns.Count - 1 - desde;
        return celda;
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
