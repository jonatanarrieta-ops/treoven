using Ivranoq.Application.Caja;
using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Caja;

public enum TonoDelDia
{
    Cuadra,
    Falta,
    Sobra,
    Neutro,
}

public sealed record EstadoDelDia(string Texto, TonoDelDia Tono)
{
    public static EstadoDelDia SinCaja { get; } = new("Sin caja", TonoDelDia.Neutro);

    public static EstadoDelDia De(DiaDeCaja dia)
    {
        ArgumentNullException.ThrowIfNull(dia);
        if (dia.Diferencia is not decimal diferencia)
        {
            return new("Sin cerrar", TonoDelDia.Neutro);
        }

        var (rotulo, tono) = Comparar(diferencia);
        return new(diferencia == 0m ? rotulo : $"{rotulo} {FormatoMoneda.Formatear(Math.Abs(diferencia))}", tono);
    }

    public static (string Rotulo, TonoDelDia Tono) Comparar(decimal diferencia) => (
        CuentaEnTexto.Rotulo(diferencia),
        diferencia switch
        {
            < 0m => TonoDelDia.Falta,
            > 0m => TonoDelDia.Sobra,
            _ => TonoDelDia.Cuadra,
        });
}
