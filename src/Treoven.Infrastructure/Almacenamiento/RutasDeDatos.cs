namespace Treoven.Infrastructure.Almacenamiento;

// Los datos van en LocalAppData para que reinstalar o actualizar el programa no los toque.
public sealed class RutasDeDatos
{
    private const string NombreCarpetaRaiz = "Ivranoq";

    public const string VariableCarpetaDatos = "IVRANOQ_CARPETA_DATOS";

    public RutasDeDatos(string carpetaRaiz)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(carpetaRaiz);
        CarpetaRaiz = carpetaRaiz;
    }

    public static string CarpetaPorDefecto() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), NombreCarpetaRaiz);

    public static RutasDeDatos PorDefecto()
    {
        string? alternativa = Environment.GetEnvironmentVariable(VariableCarpetaDatos);
        return new(string.IsNullOrWhiteSpace(alternativa) ? CarpetaPorDefecto() : alternativa);
    }

    public string CarpetaRaiz { get; }

    public string CarpetaLogs => Path.Combine(CarpetaRaiz, "logs");

    public string CarpetaRespaldos => Path.Combine(CarpetaRaiz, "respaldos");

    // No entra al respaldo porque cada recibo se vuelve a crear desde su venta (ADR-0014).
    public string CarpetaRecibos => Path.Combine(CarpetaRaiz, "recibos");

    public string ArchivoBaseDeDatos => Path.Combine(CarpetaRaiz, "ivranoq.db");

    public string CarpetaImagenesProductos => Path.Combine(CarpetaRaiz, "imagenes", "productos");

    public string CarpetaMarca => Path.Combine(CarpetaRaiz, "imagenes", "marca");

    public string CarpetaMiniaturas => Path.Combine(CarpetaImagenesProductos, "miniaturas");

    public long? BytesLibres()
    {
        try
        {
            return new DriveInfo(Path.GetPathRoot(Path.GetFullPath(CarpetaRaiz))!).AvailableFreeSpace;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            // Con los datos en una carpeta de red, Windows no lo dice.
            return null;
        }
    }
}
