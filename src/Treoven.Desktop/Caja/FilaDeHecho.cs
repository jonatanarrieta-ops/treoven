using Treoven.Application.Caja;
using Treoven.Application.Common;
using Treoven.Desktop.Common;
using Treoven.Desktop.Ventas;
using Treoven.Domain.Caja;

namespace Treoven.Desktop.Caja;

public enum SentidoDeHecho
{
    Base,
    Entra,
    Sale,
}

public sealed record FilaDeHecho(
    string Hora, string Titulo, string Detalle, string Valor, string Queda, SentidoDeHecho Sentido, bool EsDevolucion, string Lectura)
{
    // La apertura va de última aunque ya se hubiera vendido, porque es la plata con la que empieza la cuenta.
    public static IReadOnlyList<FilaDeHecho> De(DiaDeCaja caja, IReadOnlyList<HechoDeCaja> hechos)
    {
        ArgumentNullException.ThrowIfNull(caja);
        decimal queda = caja.Cuenta.Base.Valor;
        List<FilaDeHecho> filas = [Apertura(caja, conHora: hechos.All(h => h.Momento >= caja.Abierta))];
        foreach (var hecho in hechos.Reverse())
        {
            queda += hecho.Valor.Valor;
            filas.Add(De(hecho, FormatoMoneda.FormatearPromedio(queda)));
        }

        filas.Reverse();
        return filas;
    }

    // Debajo de una venta más temprana, la hora de la apertura parecería un error.
    private static FilaDeHecho Apertura(DiaDeCaja caja, bool conHora)
    {
        const string Titulo = "Abrió la caja";
        const string Detalle = "Plata para empezar";
        string hora = conHora ? FechasEnTexto.Hora(caja.Abierta) : string.Empty;
        string valor = FormatoMoneda.Formatear(caja.Cuenta.Base.Valor);
        return new(
            hora, Titulo, Detalle, valor, FormatoMoneda.FormatearPromedio(caja.Cuenta.Base.Valor), SentidoDeHecho.Base,
            EsDevolucion: false, $"{(conHora ? $"{hora}, " : null)}{Titulo}, {Detalle}, {valor}");
    }

    private static FilaDeHecho De(HechoDeCaja hecho, string queda)
    {
        var (titulo, detalle) = Contar(hecho);
        decimal valor = hecho.Valor.Valor;
        bool entra = valor > 0m;
        bool esDevolucion = hecho.Rubro == RubroDeCaja.Devoluciones;
        string hora = FechasEnTexto.Hora(hecho.Momento);
        return new(
            hora,
            titulo,
            detalle,
            PesosEnTexto.ConSigno(valor),
            queda,
            entra ? SentidoDeHecho.Entra : SentidoDeHecho.Sale,
            esDevolucion,
            $"{hora}, {titulo}, {detalle}, {(esDevolucion ? "devolución, " : null)}"
                + $"{(entra ? "entraron" : "salieron")} {FormatoMoneda.Formatear(Math.Abs(valor))}, van {queda}");
    }

    // De un pago anulado no se sabe si se anuló solo él o la venta entera, y "Anulación en la venta" sirve para los dos.
    private static (string Titulo, string Detalle) Contar(HechoDeCaja hecho)
    {
        string venta = $"venta N° {hecho.NumeroDeVenta}";
        string cliente = hecho.Detalle ?? MensajesDeVenta.SinCliente;
        return hecho.Rubro switch
        {
            RubroDeCaja.Entradas => ("Metió plata", hecho.Detalle ?? string.Empty),
            RubroDeCaja.Retiros => ("Sacó plata", hecho.Detalle ?? string.Empty),
            RubroDeCaja.Gastos => (hecho.Detalle ?? "Gasto", "Gasto pagado con plata de la caja"),
            RubroDeCaja.Devoluciones => (
                $"Anulación en la {venta}",
                $"Pago de otro día, de {hecho.Detalle ?? $"un {PrimeraLetra.EnMinuscula(MensajesDeVenta.SinCliente)}"}"),
            RubroDeCaja.Abonos => ContarAbono(hecho.EsAnulacion ? "Anuló un abono" : "Abono", venta, hecho.Detalle),
            _ => (hecho.EsAnulacion ? $"Anulación en la {venta}" : PrimeraLetra.EnMayuscula(venta), cliente),
        };
    }

    private static (string Titulo, string Detalle) ContarAbono(string que, string venta, string? cliente) => cliente is null
        ? ($"{que} a la {venta}", MensajesDeVenta.SinCliente)
        : ($"{que} de {cliente}", PrimeraLetra.EnMayuscula(venta));
}
