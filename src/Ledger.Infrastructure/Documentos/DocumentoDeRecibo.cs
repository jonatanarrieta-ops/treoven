using Ledger.Application.Configuracion;
using Ledger.Application.Ventas;
using Ledger.Domain.Configuracion;
using Ledger.Infrastructure.Almacenamiento;
using Microsoft.Extensions.Logging;

namespace Ledger.Infrastructure.Documentos;

// El recibo de una venta o de un abono, en la carpeta de recibos. Se reescribe cada vez que se pide.
public sealed class DocumentoDeRecibo(
    IServicioDeConfiguracion configuracion, IColorDeLaPaleta colores, RutasDeDatos rutas, ILogger<DocumentoDeRecibo> logger)
    : IDocumentoDeRecibo
{
    // Windows no deja reemplazar un archivo que otro está reemplazando: dos a la vez dirían que está abierto en otro programa.
    private static readonly Lock Escritura = new();

    public async Task<string> GuardarAsync(Recibo recibo, FormatoDeRecibo formato, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recibo);
        var negocio = await configuracion.ObtenerAsync(cancellationToken);
        var identidad = await configuracion.ObtenerIdentidadAsync(cancellationToken);
        string ruta = Path.Combine(rutas.CarpetaRecibos, NombreDelArchivo(recibo, formato));

        // Dibujar las páginas ocupa el procesador: fuera del hilo de la ventana, para no congelarla.
        await Task.Run(
            () =>
            {
                Directory.CreateDirectory(rutas.CarpetaRecibos);
                lock (Escritura)
                {
                    ArchivoCompleto.Escribir(
                        ruta, archivo => Dibujar(recibo, formato, negocio.Recibo, identidad, archivo), cancellationToken);
                }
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
