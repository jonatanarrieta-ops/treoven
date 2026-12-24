namespace Ledger.Infrastructure.Almacenamiento;

// En LocalAppData y no en la carpeta de instalación: reinstalar o actualizar no toca los datos.
public sealed class RutasDeDatos
{
    private const string NombreCarpetaRaiz = "Ledger";

    // Permite abrir la aplicación con otra carpeta de datos (pruebas o desarrollo) sin tocar la real.
    public const string VariableCarpetaDatos = "LEDGER_CARPETA_DATOS";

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

    // No entra al respaldo: cada recibo se vuelve a crear desde su venta (ADR-0014).
    public string CarpetaRecibos => Path.Combine(CarpetaRaiz, "recibos");

    public string ArchivoBaseDeDatos => Path.Combine(CarpetaRaiz, "ledger.db");

    public string CarpetaImagenesProductos => Path.Combine(CarpetaRaiz, "imagenes", "productos");

    public string CarpetaMarca => Path.Combine(CarpetaRaiz, "imagenes", "marca");

    public string CarpetaMiniaturas => Path.Combine(CarpetaImagenesProductos, "miniaturas");
}
