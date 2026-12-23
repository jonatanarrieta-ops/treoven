namespace Ledger.Infrastructure.Documentos;

// Escribe al lado y reemplaza al final: si algo falla, no queda un archivo a medias ni se daña el que ya estaba.
public static class ArchivoCompleto
{
    public static void Escribir(string ruta, Action<Stream> escribir, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(escribir);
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
