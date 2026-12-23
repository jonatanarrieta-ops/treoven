using Ledger.Application.Caja;
using Ledger.Desktop.Common;
using Ledger.Domain.Caja;

namespace Ledger.Desktop.Caja;

// Lo que se ve de la caja de hoy cuando ya está cerrada. LoQueCambio: vacío si nada cambió después de cerrar; esa regla,
// ContarLoQueCambio, también vale para los días anteriores.
public sealed record ResultadoDelCierre(
    string Debia, string Contado, string Rotulo, string Diferencia, TonoDelDia Tono, string Nota, string LoQueCambio)
{
    public static ResultadoDelCierre? De(DiaDeCaja dia)
    {
        ArgumentNullException.ThrowIfNull(dia);
        if (dia.Contado is not decimal contado || EstadoDelDia.DiferenciaDe(dia) is not decimal diferencia)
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
            FormatoMoneda.SinPartir(ContarLoQueCambioHoy(dia)));
    }

    // Puede cambiar un rubro, o solo los centavos, y seguir debiendo haber lo mismo: ahí no se da otra cifra.
    public static string ContarLoQueCambio(DiaDeCaja dia)
    {
        ArgumentNullException.ThrowIfNull(dia);
        return dia.CuentaCorregida is not { } corregida ? string.Empty
            : DebiaHaberLoMismo(dia, corregida) ? "Algo cambió después de cerrar."
            : $"Con lo que cambió después de cerrar, debía haber {FormatoMoneda.FormatearPromedio(corregida.Esperado.Valor)}.";
    }

    // La de hoy todavía se puede volver a abrir.
    private static string ContarLoQueCambioHoy(DiaDeCaja dia) => dia.CuentaCorregida is not { } corregida
        ? string.Empty
        : ContarLoQueCambio(dia) + (DebiaHaberLoMismo(dia, corregida)
            ? " Si quiere que quede en la cuenta, vuelva a abrirla y ciérrela contando otra vez."
            : " Vuelva a abrirla y ciérrela contando otra vez.");

    private static bool DebiaHaberLoMismo(DiaDeCaja dia, CuentaDeCaja corregida) =>
        corregida.Esperado.EnPesos() == dia.Cuenta.Esperado.EnPesos();
}
