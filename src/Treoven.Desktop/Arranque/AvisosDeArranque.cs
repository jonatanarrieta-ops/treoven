using System.IO;

namespace Treoven.Desktop.Arranque;

// Ninguno promete que el detalle quedó en el registro: si la carpeta de datos falla, tampoco se pudo escribir.
public static class AvisosDeArranque
{
    public const string ErrorInesperado =
        "Ocurrió un error inesperado.\n\n" +
        "Si el problema continúa, cierre y vuelva a abrir Ivranoq cuando no tenga una venta en pantalla.";

    public const string NoSeGuardo =
        "No se pudo guardar: lo último que hizo no quedó guardado." + QueHacerConElDisco;

    public const string FalloElDisco =
        "Ivranoq no pudo leer o guardar sus datos en el disco. Antes de repetir lo último que hizo, revise si quedó guardado." +
        QueHacerConElDisco;

    private const string QueHacerConElDisco =
        "\n\nNo cierre Ivranoq: lo que tenga en pantalla se perdería. Revise que el computador tenga espacio y vuelva a " +
        "intentarlo. Si sigue igual, pida ayuda técnica.";

    public const string NoAbrio =
        "Ivranoq no pudo abrirse por un error inesperado, así que se cerrará.\n\n" +
        "Si vuelve a pasar, pida ayuda técnica.";

    public const string YaEstaAbierto = "Ivranoq ya está abierto. Búsquelo en la barra de tareas.";

    public const string ProblemaDeDisco =
        "Ivranoq no pudo abrir sus datos por un problema del disco o de permisos, así que se cerrará.\n\n" +
        "Revise que el computador tenga espacio y vuelva a abrirlo. Si sigue igual, pida ayuda técnica.";

    public static string BaseQueNoAbre(string carpetaDeRespaldos)
    {
        string respaldos = HayRespaldos(carpetaDeRespaldos)
            ? $"Hay respaldos de sus datos en:\n{carpetaDeRespaldos}\n\n"
            : string.Empty;
        return "No se pudo abrir la base de datos de Ivranoq, así que la aplicación se cerrará.\n\n" + respaldos +
            "No borre ningún archivo y pida ayuda técnica para recuperar sus datos.";
    }

    private static bool HayRespaldos(string carpeta) =>
        Directory.Exists(carpeta)
        && Directory.EnumerateFiles(carpeta, "*.zip", new EnumerationOptions { IgnoreInaccessible = true }).Any();
}
