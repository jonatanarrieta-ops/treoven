using System.Globalization;
using Ledger.Application.Caja;
using Ledger.Application.Common;
using Ledger.Application.Configuracion;
using Ledger.Domain.Common;
using Ledger.Domain.Configuracion;
using Microsoft.Extensions.Logging;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using PdfSharp.Drawing;

namespace Ledger.Infrastructure.Documentos;

// El cierre de un día en media carta vertical, con los mismos nombres y cifras de la pantalla.
public sealed class DocumentoDeCaja(
    IServicioDeConfiguracion configuracion, IColorDeLaPaleta colores, ILogger<DocumentoDeCaja> logger) : IDocumentoDeCaja
{
    private const double TamanoNormal = 10;

    private static readonly CultureInfo Colombia = CultureInfo.GetCultureInfo("es-CO");

    public async Task GuardarAsync(DiaDeCaja caja, string ruta, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(caja);
        if (caja.Contado is not decimal contado || caja.Diferencia is not decimal diferencia)
        {
            throw new ArgumentException("Solo se guarda el cierre de una caja cerrada.", nameof(caja));
        }

        var identidad = await configuracion.ObtenerIdentidadAsync(cancellationToken);

        // Dibujar la página ocupa el procesador: fuera del hilo de la ventana, para no congelarla.
        await Task.Run(
            () => ArchivoCompleto.Escribir(ruta, archivo => Dibujar(caja, contado, diferencia, identidad, archivo), cancellationToken),
            cancellationToken);
    }

    private void Dibujar(DiaDeCaja caja, decimal contado, decimal diferencia, IdentidadDelNegocio identidad, Stream destino)
    {
        var documento = HojaDelPdf.CrearDocumento($"Cierre de caja {caja.Dia:yyyy-MM-dd}", TamanoNormal);
        var seccion = documento.AddSection();
        HojaDelPdf.PrepararMediaCarta(seccion.PageSetup);
        using var enPdf = IdentidadEnPdf.Leer(identidad, colores, logger);
        var encabezado = new EncabezadoDelNegocio(enPdf);
        encabezado.Agregar(seccion.Elements, EncabezadoDelNegocio.AnchoUtil(seccion));
        AgregarTitulo(seccion, caja.Dia);
        AgregarCuenta(seccion, caja, contado, diferencia);
        AgregarNotas(seccion, caja);

        HojaDelPdf.Escribir(documento, encabezado, destino);
    }

    private static void AgregarTitulo(Section seccion, DateOnly dia)
    {
        var titulo = seccion.AddParagraph("Cierre de caja");
        titulo.Format.Font.Size = 18;
        titulo.Format.Font.Bold = true;
        titulo.Format.SpaceBefore = 20;

        // Con el año: un papel guardado se lee mucho después.
        string fecha = dia.ToString("dddd d 'de' MMMM 'de' yyyy", Colombia);
        var subtitulo = seccion.AddParagraph(char.ToUpper(fecha[0], Colombia) + fecha[1..]);
        subtitulo.Format.Font.Name = TipografiaDelPdf.Media;
        subtitulo.Format.Font.Color = Colors.DimGray;
        subtitulo.Format.SpaceAfter = 12;
    }

    private static void AgregarCuenta(Section seccion, DiaDeCaja caja, decimal contado, decimal diferencia)
    {
        var tabla = seccion.AddTable();
        tabla.LeftPadding = tabla.RightPadding = 0;
        tabla.TopPadding = tabla.BottomPadding = 4.5;
        var ancho = Unit.FromMillimeter(46);
        tabla.AddColumn(EncabezadoDelNegocio.AnchoUtil(seccion) - ancho);
        tabla.AddColumn(ancho).Format.Alignment = ParagraphAlignment.Right;

        foreach (var renglon in CuentaEnTexto.Renglones(caja.Cuenta))
        {
            string nombre = renglon.Detalle.Length == 0 ? renglon.Nombre : $"{renglon.Nombre} {renglon.Detalle}";
            AgregarRenglon(tabla, nombre, renglon.Valor);
        }

        var debia = AgregarRenglon(tabla, "Debía haber", CuentaEnTexto.EnPesos(caja.Cuenta.Esperado), destacado: true);
        debia.Borders.Top.Width = 1;
        debia.Borders.Top.Color = Colors.Black;
        AgregarRenglon(tabla, "Contó", CuentaEnTexto.EnPesos(Money.De(contado)));
        AgregarRenglon(
            tabla, CuentaEnTexto.Rotulo(diferencia), PesosEnTexto.Formatear(Math.Abs(diferencia)), destacado: true);
    }

    private static Row AgregarRenglon(Table tabla, string nombre, string valor, bool destacado = false)
    {
        var fila = tabla.AddRow();
        fila.Borders.Bottom.Width = 0.5;
        fila.Borders.Bottom.Color = Colors.LightGray;
        fila[0].AddParagraph(nombre);
        fila[1].AddParagraph(valor);
        fila.Format.Font.Name = destacado ? TipografiaDelPdf.Normal : TipografiaDelPdf.Media;
        fila.Format.Font.Bold = destacado;
        fila.Format.Font.Size = destacado ? 11.5 : TamanoNormal;
        return fila;
    }

    private static void AgregarNotas(Section seccion, DiaDeCaja caja)
    {
        if (caja.Nota is { } nota)
        {
            var parrafo = seccion.AddParagraph();
            parrafo.Format.SpaceBefore = 14;
            parrafo.AddFormattedText("Nota: ", TextFormat.Bold);
            parrafo.AgregarTexto(nota, new XFont(TipografiaDelPdf.Normal, TamanoNormal), EncabezadoDelNegocio.AnchoUtil(seccion));
        }

        if (CuentaEnTexto.LoQueCambio(caja) is { Length: > 0 } cambio)
        {
            seccion.AddParagraph(cambio).Format.SpaceBefore = 14;
        }
    }
}
