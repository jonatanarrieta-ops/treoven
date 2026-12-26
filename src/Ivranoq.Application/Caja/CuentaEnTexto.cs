using Ivranoq.Application.Common;
using Ivranoq.Domain.Caja;
using Ivranoq.Domain.Common;

namespace Ivranoq.Application.Caja;

// El rubro es nulo en el renglón de la plata con la que se empezó.
public sealed record RenglonDeCuenta(RubroDeCaja? Rubro, string Nombre, string Valor, string Detalle = "");

public static class CuentaEnTexto
{
    public static IReadOnlyList<RenglonDeCuenta> Renglones(CuentaDeCaja cuenta)
    {
        ArgumentNullException.ThrowIfNull(cuenta);
        (RubroDeCaja Rubro, string Nombre, Money Valor, string Detalle)[] rubros =
        [
            (RubroDeCaja.Ventas, "Ventas", cuenta.Ventas, string.Empty),
            (RubroDeCaja.Abonos, "Abonos", cuenta.Abonos, string.Empty),
            (RubroDeCaja.Gastos, "Gastos", cuenta.Gastos, string.Empty),
            (RubroDeCaja.Entradas, "Metió", cuenta.Entradas, string.Empty),
            (RubroDeCaja.Retiros, "Sacó", cuenta.Retiros, string.Empty),
            (RubroDeCaja.Devoluciones, "Devoluciones", cuenta.Devoluciones, "de otros días"),
        ];
        return
        [
            new(null, "Empezó con", EnPesos(cuenta.Base)),
            .. rubros
                .Where(r => r.Valor.EnPesos() != Money.Cero)
                .Select(r => new RenglonDeCuenta(r.Rubro, r.Nombre, PesosEnTexto.ConSigno(r.Valor.EnPesos().Valor), r.Detalle)),
        ];
    }

    public static string EnPesos(Money valor) => PesosEnTexto.Formatear(valor.EnPesos().Valor);

    public static string Rotulo(decimal diferencia) => diferencia switch
    {
        < 0m => "Faltaron",
        > 0m => "Sobraron",
        _ => "Cuadró",
    };

    public static string LoQueCambio(DiaDeCaja dia)
    {
        ArgumentNullException.ThrowIfNull(dia);
        return dia.CuentaCorregida is not { } corregida ? string.Empty
            : dia.CambioSinMoverElTotal ? "Algo cambió después de cerrar."
            : PesosEnTexto.SinPartir($"Con lo que cambió después de cerrar, debía haber {EnPesos(corregida.Esperado)}.");
    }
}
