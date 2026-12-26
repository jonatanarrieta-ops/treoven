using System.Globalization;
using System.Text.RegularExpressions;
using Ivranoq.Application.Common;

namespace Ivranoq.Desktop.Common;

public static partial class FormatoMoneda
{
    // Es solo para mostrar. Lo que se va a volver a leer sale de ParaEditar.
    public static string Formatear(decimal valor) => PesosEnTexto.Formatear(valor);

    public static string FormatearPromedio(decimal valor) => Formatear(EnPesos(valor));

    public static decimal EnPesos(decimal valor) => Math.Round(valor, MidpointRounding.AwayFromZero);

    public static string SinPartir(string texto) => PesosEnTexto.SinPartir(texto);

    public static string ParaEditar(decimal valor) =>
        valor.ToString(EsEntero(valor) ? "#,0" : "#,0.00", CultureInfo.CurrentCulture);

    // El punto solo separa miles, pero .NET lo ignora esté donde esté y guardaría "45.50" como 4.550.
    // En "35,000" y "0.500" no se sabe qué se quiso escribir, y también se rechazan.
    public static bool TryInterpretar(string? texto, out decimal valor)
    {
        valor = 0m;
        if (string.IsNullOrWhiteSpace(texto))
        {
            return false;
        }

        string limpio = texto.Replace("$", string.Empty, StringComparison.Ordinal).Trim();
        if (DecimalesDeMas().IsMatch(limpio) || (limpio.Contains('.', StringComparison.Ordinal) && !ConMiles().IsMatch(limpio)))
        {
            return false;
        }

        return decimal.TryParse(limpio, NumberStyles.Number, CultureInfo.CurrentCulture, out valor);
    }

    [GeneratedRegex(@"^-?[1-9][0-9]{0,2}(\.[0-9]{3})+(,[0-9]*)?$")]
    private static partial Regex ConMiles();

    [GeneratedRegex(",[0-9]{3}")]
    private static partial Regex DecimalesDeMas();

    private static bool EsEntero(decimal valor) => valor == decimal.Truncate(valor);
}
