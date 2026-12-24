using Ledger.Application.Ventas;
using Ledger.Domain.Configuracion;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using PdfSharp.Drawing;

namespace Ledger.Infrastructure.Documentos;

// Para imprimir. Si no cabe sigue en otra hoja, que dice de qué recibo es y repite el encabezado de la tabla y el pie.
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
        var encabezado = new EncabezadoDelNegocio(identidad) { Datos = Datos() };
        ReservarEncabezado(seccion, encabezado, ancho);
        ReservarPie(seccion, ancho);
        var piezas = new PiezasDeRecibo(seccion.Elements, ancho, Tamanos, anulado: recibo.Anulacion is not null);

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
        string?[] contacto = [ReciboEnTexto.Direccion(negocio), ReciboEnTexto.Telefono(negocio)];
        string?[] datos = [ReciboEnTexto.Documento(negocio), string.Join(", ", contacto.OfType<string>())];
        return [.. datos.OfType<string>().Where(d => d.Length > 0)];
    }

    // El del negocio en la primera hoja; en las demás, de qué recibo son. MigraDoc deja el mismo margen en todas: el del más alto.
    private void ReservarEncabezado(Section seccion, EncabezadoDelNegocio encabezado, double ancho)
    {
        encabezado.Agregar(seccion.Headers.FirstPage.Elements, ancho);
        string?[] cualEs = [identidad.Nombre, ReciboEnTexto.Titulo(recibo), recibo.Anulacion is null ? null : "ANULADO"];
        PiezasDeRecibo.Escribir(
            seccion.Headers.Primary.AddParagraph(),
            string.Join(" · ", cualEs.Where(t => t is { Length: > 0 })),
            PiezasDeRecibo.Letra(Tamanos.Pequeno),
            ancho).Format.Font.Color = HojaDelPdf.GrisSecundario;
        var hoja = seccion.PageSetup;
        hoja.DifferentFirstPageHeaderFooter = true;
        hoja.HeaderDistance = hoja.TopMargin;
        hoja.TopMargin = hoja.TopMargin.Point + Medir(elementos => encabezado.Agregar(elementos, ancho));
    }

    // Abajo en cada hoja: el margen crece con el largo del mensaje.
    private void ReservarPie(Section seccion, double ancho)
    {
        double alto = Medir(elementos => AgregarPie(elementos, ancho));
        AgregarPie(seccion.Footers.FirstPage.Elements, ancho);
        AgregarPie(seccion.Footers.Primary.Elements, ancho);
        var hoja = seccion.PageSetup;
        hoja.FooterDistance = hoja.BottomMargin;
        hoja.BottomMargin = hoja.BottomMargin.Point + alto + 14;
    }

    // MigraDoc no le aparta el sitio a un encabezado ni a un pie: se mide en una hoja sola.
    private static double Medir(Action<DocumentElements> agregar)
    {
        var prueba = HojaDelPdf.CrearDocumento(string.Empty, Tamanos.Normal);
        var sola = prueba.AddSection();
        HojaDelPdf.PrepararMediaCarta(sola.PageSetup);
        agregar(sola.Elements);
        return PiezasDeRecibo.MedirAlto(prueba) - sola.PageSetup.TopMargin.Point;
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
        if (ReciboEnTexto.Cliente(recibo) is { } cliente)
        {
            var parrafo = PiezasDeRecibo.Escribir(fila[0].AddParagraph(), cliente, pequena, ancho - derecha);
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
