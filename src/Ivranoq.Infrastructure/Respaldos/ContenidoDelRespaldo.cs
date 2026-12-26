using System.IO.Compression;

namespace Ivranoq.Infrastructure.Respaldos;

internal static class ContenidoDelRespaldo
{
    public const string NoEsRespaldo = "Ese archivo no es un respaldo de Ivranoq o está dañado.";

    private const string EntradaBase = "ivranoq.db";
    private const string PrefijoImagenes = "imagenes/";

    public static void Escribir(
        string copiaDeLaBase, string carpetaImagenes, string destino, CancellationToken cancellationToken)
    {
        using var archivo = new FileStream(destino, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        using (var zip = new ZipArchive(archivo, ZipArchiveMode.Create, leaveOpen: true))
        {
            zip.CreateEntryFromFile(copiaDeLaBase, EntradaBase, CompressionLevel.Optimal);
            if (Directory.Exists(carpetaImagenes))
            {
                foreach (string imagen in Directory.EnumerateFiles(carpetaImagenes, "*", SearchOption.AllDirectories))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    string relativa = Path.GetRelativePath(carpetaImagenes, imagen).Replace('\\', '/');
                    zip.CreateEntryFromFile(imagen, PrefijoImagenes + relativa, CompressionLevel.NoCompression);
                }
            }
        }

        // Si se va la luz después de ponerle el nombre definitivo, el archivo debe estar completo.
        archivo.Flush(flushToDisk: true);
    }

    // Devuelve cuándo se hizo el respaldo. Se toma de adentro porque el archivo se pudo copiar o cambiar de nombre.
    public static DateTimeOffset ExtraerBase(string archivoZip, string destino)
    {
        using var zip = ZipFile.OpenRead(archivoZip);
        var entrada = zip.GetEntry(EntradaBase) ?? throw new InvalidDataException(NoEsRespaldo);
        Extraer(entrada, destino);
        return entrada.LastWriteTime;
    }

    public static void ExtraerImagenes(string archivoZip, string destino)
    {
        Directory.CreateDirectory(destino);
        string raiz = Path.GetFullPath(destino) + Path.DirectorySeparatorChar;
        using var zip = ZipFile.OpenRead(archivoZip);
        foreach (var entrada in zip.Entries.Where(e => e.FullName.StartsWith(PrefijoImagenes, StringComparison.Ordinal) && e.Name.Length > 0))
        {
            string ruta = Path.GetFullPath(Path.Combine(destino, entrada.FullName[PrefijoImagenes.Length..]));

            // Una entrada con "..\" no debe escribir fuera de la carpeta de imágenes.
            if (!ruta.StartsWith(raiz, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(NoEsRespaldo);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
            Extraer(entrada, ruta);
        }
    }

    // Lo restaurado tiene que estar en el disco antes de borrar lo que reemplaza.
    private static void Extraer(ZipArchiveEntry entrada, string destino)
    {
        using var origen = entrada.Open();
        using var archivo = new FileStream(destino, FileMode.Create, FileAccess.Write, FileShare.None);
        origen.CopyTo(archivo);
        archivo.Flush(flushToDisk: true);
    }
}
