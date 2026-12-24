namespace Ledger.Application.Ventas;

// Con qué se pagó, dentro de una frase: "en efectivo", "con Nequi". Igual en el recibo y en la pantalla.
public static class FormaDePagoEnTexto
{
    private const string Efectivo = "Efectivo";

    public static string ConQue(string metodo)
    {
        ArgumentNullException.ThrowIfNull(metodo);
        return metodo.Equals(Efectivo, StringComparison.OrdinalIgnoreCase) ? "en efectivo" : $"con {metodo}";
    }
}
