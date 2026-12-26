namespace Ivranoq.Desktop.Common;

public static class MensajesDeDescarte
{
    public static string SinGuardar(string nombre) => $"Los cambios de \"{nombre}\" no se han guardado. Si sigue, se pierden.";

    public static string CambiosDe(string nombre) => $"¿Descartar los cambios de \"{nombre}\"? Lo que escribió no se guardará.";
}
