namespace Ivranoq.Domain.Common;

public static class MotivoDeAnulacion
{
    public const string Falta = "Escriba el motivo de la anulación.";

    internal static Resultado Validar(string? motivo, int longitudMaxima)
    {
        if (string.IsNullOrWhiteSpace(motivo))
        {
            return Resultado.Fallo(Falta);
        }

        return motivo.Trim().Length > longitudMaxima
            ? Resultado.Fallo($"El motivo no puede tener más de {longitudMaxima} caracteres.")
            : Resultado.Exito();
    }
}
