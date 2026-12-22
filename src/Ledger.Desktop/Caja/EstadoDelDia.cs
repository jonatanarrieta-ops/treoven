using Ledger.Application.Caja;
using Ledger.Desktop.Common;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Caja;

public enum TonoDelDia
{
    Cuadra,
    Falta,
    Sobra,
    Neutro,
}

// Cómo quedó la caja de un día, en una píldora: "Cuadró", "Faltaron $ 5.000", "Sin caja".
public sealed record EstadoDelDia(string Texto, TonoDelDia Tono)
{
    public static EstadoDelDia SinCaja { get; } = new("Sin caja", TonoDelDia.Neutro);

    public static EstadoDelDia De(DiaDeCaja dia)
    {
        if (DiferenciaDe(dia) is not decimal diferencia)
        {
            return new("Sin cerrar", TonoDelDia.Neutro);
        }

        var (rotulo, tono) = Comparar(diferencia);
        return new(diferencia == 0m ? rotulo : $"{rotulo} {FormatoMoneda.Formatear(Math.Abs(diferencia))}", tono);
    }

    // En pesos enteros, como al cerrar. Negativa si falta plata; nula si la caja sigue abierta.
    public static decimal? DiferenciaDe(DiaDeCaja dia)
    {
        ArgumentNullException.ThrowIfNull(dia);
        return dia.Contado is decimal contado ? dia.Cuenta.DiferenciaCon(Money.De(contado)).Valor : null;
    }

    public static (string Rotulo, TonoDelDia Tono) Comparar(decimal diferencia) => diferencia switch
    {
        < 0m => ("Faltaron", TonoDelDia.Falta),
        > 0m => ("Sobraron", TonoDelDia.Sobra),
        _ => ("Cuadró", TonoDelDia.Cuadra),
    };
}
