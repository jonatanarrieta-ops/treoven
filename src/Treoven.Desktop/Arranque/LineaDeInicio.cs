using System.Globalization;

namespace Treoven.Desktop.Arranque;

// La persona envía el registro para pedir ayuda, así que no lleva el nombre del equipo, del usuario ni del negocio.
public static class LineaDeInicio
{
    private const double Giga = 1024 * 1024 * 1024;

    public static string Texto(long? bytesLibres)
    {
        string version = typeof(LineaDeInicio).Assembly.GetName().Version?.ToString(3) ?? "desconocida";
        string espacio = bytesLibres is long bytes
            ? string.Create(CultureInfo.InvariantCulture, $"{bytes / Giga:0.0} GB libres")
            : "espacio libre desconocido";
        return $"Treoven {version} de {Bits(Environment.Is64BitProcess)} bits, en Windows {Environment.OSVersion.Version} de " +
            $"{Bits(Environment.Is64BitOperatingSystem)} bits, con {espacio}";
    }

    private static int Bits(bool son64) => son64 ? 64 : 32;
}
