namespace Ivranoq.Infrastructure.Documentos;

// Escribe en un archivo aparte y reemplaza al final. Si algo falla, no queda uno a medias ni se daña el que ya estaba.
public static class ArchivoCompleto
{
    // PDFsharp comparte las letras entre documentos, y dos dibujados a la vez salen con los tamaños mezclados. Windows tampoco deja
    // reemplazar un archivo que otro está reemplazando.
    private static readonly Lock UnoALaVez = new();

    public static void Escribir(string ruta, Action<Stream> escribir, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(escribir);
        lock (UnoALaVez)
        {
            EscribirYReemplazar(ruta, escribir, cancellationToken);
        }
    }

    private static void EscribirYReemplazar(string ruta, Action<Stream> escribir, CancellationToken cancellationToken)
    {
        string temporal = $"{ruta}.{Guid.NewGuid():N}.tmp";
        try
        {
            using (var archivo = File.Create(temporal))
            {
                escribir(archivo);
            }

            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporal, ruta, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporal))
            {
                File.Delete(temporal);
            }
        }
    }
}
