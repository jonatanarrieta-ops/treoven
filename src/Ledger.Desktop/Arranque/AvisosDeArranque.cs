using System.IO;

namespace Ledger.Desktop.Arranque;

// Ninguno promete que el detalle quedó en el registro: si la carpeta de datos falla, tampoco se pudo escribir.
public static class AvisosDeArranque
{
    public const string ErrorInesperado =
        "Ocurrió un error inesperado.\n\nSi el problema continúa, cierre y vuelva a abrir Ledger.";

    public const string NoAbrio =
        "Ledger no pudo abrirse por un error inesperado, así que se cerrará.\n\n" +
        "Sus datos no se modificaron. Si vuelve a pasar, pida ayuda técnica.";

    public const string YaEstaAbierto = "Ledger ya está abierto. Búsquelo en la barra de tareas.";

    public const string ProblemaDeDisco =
        "Ledger no pudo abrir sus datos por un problema del disco o de permisos, así que se cerrará.\n\n" +
        "Revise que el computador tenga espacio y vuelva a abrirlo. Si sigue igual, pida ayuda técnica.";

    public static string BaseQueNoAbre(string carpetaDeRespaldos)
    {
        string respaldos = HayRespaldos(carpetaDeRespaldos)
            ? $"Hay respaldos de sus datos en:\n{carpetaDeRespaldos}\n\n"
            : string.Empty;
        return "No se pudo abrir la base de datos de Ledger, así que la aplicación se cerrará.\n\n" + respaldos +
            "No borre ningún archivo y pida ayuda técnica para recuperar sus datos.";
    }

    private static bool HayRespaldos(string carpeta) =>
        Directory.Exists(carpeta)
        && Directory.EnumerateFiles(carpeta, "*.zip", new EnumerationOptions { IgnoreInaccessible = true }).Any();
}
