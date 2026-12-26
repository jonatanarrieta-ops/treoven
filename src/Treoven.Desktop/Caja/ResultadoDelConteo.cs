using Treoven.Desktop.Common;

namespace Treoven.Desktop.Caja;

public sealed record ResultadoDelConteo(string Rotulo, string Cifra, TonoDelDia Tono)
{
    public string Lectura => Cifra.Length == 0 ? Rotulo : $"{Rotulo} {Cifra}";

    public static ResultadoDelConteo De(decimal diferencia)
    {
        var tono = EstadoDelDia.Comparar(diferencia).Tono;
        return tono switch
        {
            TonoDelDia.Falta => new("Faltan", FormatoMoneda.Formatear(-diferencia), tono),
            TonoDelDia.Sobra => new("Sobran", FormatoMoneda.Formatear(diferencia), tono),
            _ => new("Cuadra", string.Empty, tono),
        };
    }
}
