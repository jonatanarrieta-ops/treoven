using Ivranoq.Application.Configuracion;
using Ivranoq.Application.Ventas;
using Ivranoq.Domain.Configuracion;
using Ivranoq.Infrastructure.Almacenamiento;
using Microsoft.Extensions.Logging;

namespace Ivranoq.Infrastructure.Documentos;

public sealed class DocumentoDeRecibo(
    IServicioDeConfiguracion configuracion, IColorDeLaPaleta colores, RutasDeDatos rutas, ILogger<DocumentoDeRecibo> logger)
    : IDocumentoDeRecibo
{
    public async Task<string> GuardarAsync(Recibo recibo, FormatoDeRecibo formato, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recibo);
        var negocio = await configuracion.ObtenerAsync(cancellationToken);
        var identidad = await configuracion.ObtenerIdentidadAsync(cancellationToken);
        string ruta = Path.Combine(rutas.CarpetaRecibos, NombreDelArchivo(recibo, formato));

        await Task.Run(
            () =>
            {
                Directory.CreateDirectory(rutas.CarpetaRecibos);
                ArchivoCompleto.Escribir(
                    ruta, archivo => Dibujar(recibo, formato, negocio.Recibo, identidad, archivo), cancellationToken);
            },
            cancellationToken);
        return ruta;
    }

    private static string NombreDelArchivo(Recibo recibo, FormatoDeRecibo formato) =>
        formato == FormatoDeRecibo.MediaCarta ? $"Recibo {recibo.Numero} media carta.pdf" : $"Recibo {recibo.Numero}.pdf";

    private void Dibujar(
        Recibo recibo, FormatoDeRecibo formato, DatosDelRecibo negocio, IdentidadDelNegocio identidad, Stream destino)
    {
        using var enPdf = IdentidadEnPdf.Leer(identidad, colores, logger);
        if (formato == FormatoDeRecibo.MediaCarta)
        {
            new ReciboEnMediaCarta(recibo, negocio, enPdf).Escribir(destino);
        }
        else
        {
            new ReciboEnTirilla(recibo, negocio, enPdf).Escribir(destino);
        }
    }
}
