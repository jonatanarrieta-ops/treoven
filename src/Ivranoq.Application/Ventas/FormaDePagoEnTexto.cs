namespace Ivranoq.Application.Ventas;

public static class FormaDePagoEnTexto
{
    private const string Efectivo = "Efectivo";

    public static string ConQue(string metodo)
    {
        ArgumentNullException.ThrowIfNull(metodo);
        return metodo.Equals(Efectivo, StringComparison.OrdinalIgnoreCase) ? "en efectivo" : $"con {metodo}";
    }
}
