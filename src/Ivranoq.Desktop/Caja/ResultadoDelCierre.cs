using Ivranoq.Application.Caja;
using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Caja;

public sealed record ResultadoDelCierre(
    string Debia, string Contado, string Rotulo, string Diferencia, TonoDelDia Tono, string Nota, string LoQueCambio)
{
    public static ResultadoDelCierre? De(DiaDeCaja dia)
    {
        ArgumentNullException.ThrowIfNull(dia);
        if (dia.Contado is not decimal contado || dia.Diferencia is not decimal diferencia)
        {
            return null;
        }

        var (rotulo, tono) = EstadoDelDia.Comparar(diferencia);
        return new(
            FormatoMoneda.FormatearPromedio(dia.Cuenta.Esperado.Valor),
            FormatoMoneda.FormatearPromedio(contado),
            rotulo,
            FormatoMoneda.Formatear(Math.Abs(diferencia)),
            tono,
            dia.Nota is null ? string.Empty : $"Nota: {dia.Nota}",
            ContarLoQueCambioHoy(dia));
    }

    private static string ContarLoQueCambioHoy(DiaDeCaja dia) => dia.CuentaCorregida is null
        ? string.Empty
        : CuentaEnTexto.LoQueCambio(dia) + (dia.CambioSinMoverElTotal
            ? " Si quiere que quede en la cuenta, vuelva a abrirla y ciérrela contando otra vez."
            : " Vuelva a abrirla y ciérrela contando otra vez.");
}
