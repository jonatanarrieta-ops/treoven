using Ledger.Application.Ventas;
using Ledger.Domain.Configuracion;
using MigraDoc.DocumentObjectModel;

namespace Ledger.Infrastructure.Documentos;

// De 80 mm de ancho y tan larga como su contenido: en el celular se lee sin ampliar.
internal sealed class ReciboEnTirilla(Recibo recibo, DatosDelRecibo negocio, IdentidadEnPdf identidad)
{
    // Un PDF no admite hojas de más de 14.400 puntos; de ahí en adelante sigue en otra página.
    private const double AltoMaximo = 14_000;
    private const double MargenVertical = 16;

    private static readonly TamanosDeRecibo Tamanos = new(Normal: 9.5, Pequeno: 8.5, Principal: 12.75, Deuda: 11);

    public void Escribir(Stream destino)
    {
        // MigraDoc no dibuja dos veces el mismo documento: uno se mide y otro se escribe.
        double alto = PiezasDeRecibo.MedirAlto(Armar(AltoMaximo).Documento) + MargenVertical;
        var (documento, encabezado) = Armar(Math.Min(alto, AltoMaximo));
        HojaDelPdf.Escribir(documento, encabezado, destino);
    }

    private (Document Documento, EncabezadoDelNegocio Encabezado) Armar(double alto)
    {
        var documento = HojaDelPdf.CrearDocumento(ReciboEnTexto.Titulo(recibo), Tamanos.Normal);
        var seccion = documento.AddSection();
        var hoja = seccion.PageSetup;
        (hoja.PageWidth, hoja.PageHeight) = (Unit.FromMillimeter(80), alto);
        hoja.LeftMargin = hoja.RightMargin = Unit.FromMillimeter(5);
        hoja.TopMargin = hoja.BottomMargin = MargenVertical;
        double ancho = EncabezadoDelNegocio.AnchoUtil(seccion).Point;
        var piezas = new PiezasDeRecibo(seccion.Elements, ancho, Tamanos, anulado: recibo.Anulacion is not null);

        string?[] datos = [ReciboEnTexto.Documento(negocio), ReciboEnTexto.Direccion(negocio), ReciboEnTexto.Telefono(negocio)];
        var encabezado = new EncabezadoDelNegocio(identidad) { Datos = [.. datos.OfType<string>()], Centrado = true };
        encabezado.Agregar(seccion.Elements, ancho);
        if (recibo.Anulacion is { } anulacion)
        {
            piezas.AgregarAnulacion(anulacion);
        }

        AgregarTitulo(seccion, ancho);
        AgregarProductos(seccion.Elements, ancho, piezas);
        piezas.AgregarCuentas(recibo, ancho);
        piezas.AgregarEspacio(12);
        piezas.AgregarPie(negocio.Mensaje, ParagraphAlignment.Center);
        return (documento, encabezado);
    }

    private void AgregarTitulo(Section seccion, double ancho)
    {
        var titulo = PiezasDeRecibo.Escribir(
            seccion.AddParagraph(), ReciboEnTexto.Titulo(recibo), PiezasDeRecibo.Letra(12, negrilla: true), ancho);
        titulo.Format.SpaceBefore = 12;
        titulo.Format.Borders.Top.Width = 0.75;
        titulo.Format.Borders.DistanceFromTop = 9;

        var letra = PiezasDeRecibo.Letra(9);
        var ultimo = PiezasDeRecibo.Escribir(seccion.AddParagraph(), ReciboEnTexto.Fecha(recibo), letra, ancho);
        ultimo.Format.Font.Color = HojaDelPdf.GrisSecundario;
        if (ReciboEnTexto.Cliente(recibo) is { } cliente)
        {
            ultimo = PiezasDeRecibo.Escribir(seccion.AddParagraph(), cliente, letra, ancho);
            ultimo.Format.Font.Color = HojaDelPdf.GrisSecundario;
        }

        ultimo.Format.SpaceAfter = 6;
    }

    // Cada producto es su propia tabla: así el nombre usa todo lo que su cifra le deja.
    private void AgregarProductos(DocumentElements elementos, double ancho, PiezasDeRecibo piezas)
    {
        var letra = PiezasDeRecibo.Letra(Tamanos.Normal);
        var letraDelValor = PiezasDeRecibo.Letra(Tamanos.Normal, negrilla: true);
        var letraDelDetalle = PiezasDeRecibo.Letra(Tamanos.Pequeno);
        foreach (var linea in recibo.Lineas)
        {
            string subtotal = ReciboEnTexto.Pesos(linea.Subtotal);
            string detalle = $"{linea.Cantidad}\u00A0× {ReciboEnTexto.Pesos(linea.PrecioUnitario)}";
            double anchoDelValor = TextoDelPdf.Medir(subtotal, letraDelValor) + PiezasDeRecibo.EntreNombreYValor;
            double anchoDelNombre = ancho - anchoDelValor;

            var tabla = elementos.AddTable();
            tabla.LeftPadding = tabla.RightPadding = 0;
            tabla.AddColumn(anchoDelNombre);
            tabla.AddColumn(anchoDelValor).Format.Alignment = ParagraphAlignment.Right;
            var fila = tabla.AddRow();
            fila.Format.Font.Color = piezas.Tinta;
            fila.TopPadding = fila.BottomPadding = 5.25;
            PiezasDeRecibo.Separar(fila);
            if (TextoDelPdf.Dibujable(linea.Producto) is { } producto)
            {
                PiezasDeRecibo.Escribir(fila[0].AddParagraph(), producto, letra, anchoDelNombre);
            }

            PiezasDeRecibo.Escribir(fila[0].AddParagraph(), detalle, letraDelDetalle, anchoDelNombre)
                .Format.Font.Color = piezas.TintaDeLaNota;
            PiezasDeRecibo.Escribir(fila[1].AddParagraph(), subtotal, letraDelValor, anchoDelValor);
        }
    }
}
