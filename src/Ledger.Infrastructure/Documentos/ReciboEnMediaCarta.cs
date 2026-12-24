using Ledger.Application.Ventas;
using Ledger.Domain.Configuracion;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using PdfSharp.Drawing;

namespace Ledger.Infrastructure.Documentos;

// Para imprimir. Si no cabe sigue en otra hoja, con el encabezado de la tabla y el pie repetidos.
internal sealed class ReciboEnMediaCarta(Recibo recibo, DatosDelRecibo negocio, IdentidadEnPdf identidad)
{
    private const double AnchoDeLasCuentas = 191;
    private const double EntreColumnas = 16;

    private static readonly TamanosDeRecibo Tamanos = new(Normal: 9.25, Pequeno: 8.25, Principal: 14, Deuda: 10.25);

    public void Escribir(Stream destino)
    {
        var documento = HojaDelPdf.CrearDocumento(ReciboEnTexto.Titulo(recibo), Tamanos.Normal);
        var seccion = documento.AddSection();
        HojaDelPdf.PrepararMediaCarta(seccion.PageSetup);
        double ancho = EncabezadoDelNegocio.AnchoUtil(seccion).Point;
        ReservarPie(seccion, ancho);
        var piezas = new PiezasDeRecibo(seccion.Elements, ancho, Tamanos, anulado: recibo.Anulacion is not null);

        var encabezado = new EncabezadoDelNegocio(identidad) { Datos = Datos() };
        encabezado.Agregar(seccion);
        if (recibo.Anulacion is { } anulacion)
        {
            piezas.AgregarAnulacion(anulacion);
        }

        AgregarTitulo(piezas, seccion, ancho);
        if (recibo.Lineas.Count > 0)
        {
            AgregarProductos(seccion, ancho, piezas.Tinta);
        }

        piezas.AgregarCuentas(recibo, recibo.Abono is null ? AnchoDeLasCuentas : ancho);

        HojaDelPdf.Escribir(documento, encabezado, destino);
    }

    private string[] Datos()
    {
        string?[] contacto = [negocio.Direccion, ReciboEnTexto.Telefono(negocio)];
        string?[] datos = [ReciboEnTexto.Documento(negocio), string.Join(", ", contacto.OfType<string>())];
        return [.. datos.OfType<string>().Where(d => d.Length > 0)];
    }

    // Abajo en cada hoja. MigraDoc no le aparta el sitio: se mide solo, y el margen crece con el largo del mensaje.
    private void ReservarPie(Section seccion, double ancho)
    {
        var prueba = HojaDelPdf.CrearDocumento(string.Empty, Tamanos.Normal);
        var sola = prueba.AddSection();
        HojaDelPdf.PrepararMediaCarta(sola.PageSetup);
        AgregarPie(sola.Elements, ancho);
        double alto = PiezasDeRecibo.MedirAlto(prueba) - sola.PageSetup.TopMargin.Point;

        AgregarPie(seccion.Footers.Primary.Elements, ancho);
        var hoja = seccion.PageSetup;
        hoja.FooterDistance = hoja.BottomMargin;
        hoja.BottomMargin = hoja.BottomMargin.Point + alto + 14;
    }

    private void AgregarPie(DocumentElements elementos, double ancho) =>
        new PiezasDeRecibo(elementos, ancho, Tamanos).AgregarPie(negocio.Mensaje, ParagraphAlignment.Left);

    // El título y el cliente a la izquierda; el número y la fecha, a la derecha.
    private void AgregarTitulo(PiezasDeRecibo piezas, Section seccion, double ancho)
    {
        var grande = PiezasDeRecibo.Letra(14.75, negrilla: true);
        var pequena = PiezasDeRecibo.Letra(8.5);
        string numero = ReciboEnTexto.Numero(recibo);
        string fecha = ReciboEnTexto.Fecha(recibo);
        double derecha = Math.Max(TextoDelPdf.Medir(numero, grande), TextoDelPdf.Medir(fecha, pequena)) + EntreColumnas;

        piezas.AgregarEspacio(17);
        var tabla = seccion.AddTable();
        tabla.LeftPadding = tabla.RightPadding = 0;
        tabla.AddColumn(ancho - derecha);
        tabla.AddColumn(derecha).Format.Alignment = ParagraphAlignment.Right;
        var fila = tabla.AddRow();
        (fila.TopPadding, fila.BottomPadding) = (12, 8);
        fila.Borders.Top.Width = 0.75;
        PiezasDeRecibo.Escribir(fila[0].AddParagraph(), recibo.Titulo, grande, ancho - derecha);
        PiezasDeRecibo.Escribir(fila[1].AddParagraph(), numero, grande, derecha);
        PiezasDeRecibo.Escribir(fila[1].AddParagraph(), fecha, pequena, derecha).Format.Font.Color = HojaDelPdf.GrisSecundario;
        if (recibo.Cliente is { } cliente)
        {
            var parrafo = PiezasDeRecibo.Escribir(fila[0].AddParagraph(), $"Cliente: {cliente}", pequena, ancho - derecha);
            parrafo.Format.Font.Color = HojaDelPdf.GrisSecundario;
        }
    }

    private void AgregarProductos(Section seccion, double ancho, Color tinta)
    {
        string[] titulos = ["Producto", "Cantidad", "Precio", "Subtotal"];
        string[][] filas =
        [
            .. recibo.Lineas.Select(l => new[]
            {
                l.Producto, $"{l.Cantidad}", ReciboEnTexto.Pesos(l.PrecioUnitario), ReciboEnTexto.Pesos(l.Subtotal),
            }),
        ];
        var letra = PiezasDeRecibo.Letra(Tamanos.Normal);
        var letraDelTitulo = PiezasDeRecibo.LetraMedia(Tamanos.Pequeno);

        // Cada cifra ocupa lo que mide la más larga de su columna; el nombre, todo lo demás.
        double Columna(int i) => EntreColumnas
            + Math.Max(TextoDelPdf.Medir(titulos[i], letraDelTitulo), filas.Max(f => TextoDelPdf.Medir(f[i], letra)));
        double[] cifras = [Columna(1), Columna(2), Columna(3)];
        double[] anchos = [ancho - cifras.Sum(), .. cifras];

        var tabla = seccion.AddTable();
        tabla.LeftPadding = tabla.RightPadding = 0;
        foreach (double columna in anchos)
        {
            tabla.AddColumn(columna).Format.Alignment = tabla.Columns.Count == 1 ? ParagraphAlignment.Left : ParagraphAlignment.Right;
        }

        var encabezado = tabla.AddRow();
        encabezado.HeadingFormat = true;
        encabezado.Format.Font.Color = HojaDelPdf.GrisSecundario;
        encabezado.TopPadding = encabezado.BottomPadding = 3.5;
        encabezado.Borders.Bottom.Width = 0.75;
        Llenar(encabezado, titulos, letraDelTitulo, anchos);
        foreach (string[] textos in filas)
        {
            var fila = tabla.AddRow();
            fila.Format.Font.Color = tinta;
            fila.TopPadding = fila.BottomPadding = 5.5;
            PiezasDeRecibo.Separar(fila);
            Llenar(fila, textos, letra, anchos);
        }
    }

    private static void Llenar(Row fila, string[] textos, XFont letra, double[] anchos)
    {
        for (int i = 0; i < textos.Length; i++)
        {
            PiezasDeRecibo.Escribir(fila[i].AddParagraph(), textos[i], letra, anchos[i]);
        }
    }
}
