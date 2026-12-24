using System.Globalization;
using Ledger.Application.Common;
using Ledger.Application.Ventas;
using Ledger.Domain.Configuracion;

namespace Ledger.Infrastructure.Documentos;

internal enum TipoDeCuenta
{
    Corriente,
    Principal,
    Pago,
    Deuda,
}

// Un renglón de las cuentas. Nota: lo que se aclara debajo, en pequeño.
internal sealed record CuentaDelRecibo(TipoDeCuenta Tipo, string Nombre, string Valor, string? Nota = null);

// Las palabras del recibo, iguales en los dos formatos.
internal static class ReciboEnTexto
{
    public const string NoEsFactura = "Este documento no es una factura electrónica.";

    private static readonly CultureInfo Colombia = CultureInfo.GetCultureInfo("es-CO");

    public static string Numero(Recibo recibo) => $"N°\u00A0{recibo.Numero}";

    public static string Titulo(Recibo recibo) => $"{recibo.Titulo} {Numero(recibo)}";

    public static string Fecha(Recibo recibo) => recibo.ConHora
        ? $"{Dia(recibo.Fecha)}, {recibo.Fecha.ToString("h:mm tt", Colombia)}"
        : Dia(recibo.Fecha);

    public static string Anulacion(AnulacionDeRecibo anulacion)
    {
        string dia = $"El {Dia(anulacion.Fecha)}.";
        return TextoDelPdf.Dibujable(anulacion.Motivo)?.TrimEnd('.') is { Length: > 0 } motivo
            ? $"{dia} Motivo: {motivo}{(motivo[^1] is '?' or '!' or '…' ? string.Empty : ".")}"
            : dia;
    }

    public static string? Cliente(Recibo recibo) => TextoDelPdf.Dibujable(recibo.Cliente) is { } cliente ? $"Cliente: {cliente}" : null;

    // Los montos exactos, y el signo siempre junto a su cifra.
    public static string Pesos(decimal valor) => PesosEnTexto.SinPartir(PesosEnTexto.Formatear(valor));

    public static string? Documento(DatosDelRecibo negocio) => ConRotulo("NIT o cédula", negocio.Documento);

    public static string? Direccion(DatosDelRecibo negocio) => TextoDelPdf.Dibujable(negocio.Direccion);

    public static string? Telefono(DatosDelRecibo negocio) => ConRotulo("Tel.", negocio.Telefono);

    public static IEnumerable<CuentaDelRecibo> Cuentas(Recibo recibo)
    {
        if (recibo.Abono is { } abono)
        {
            yield return new(TipoDeCuenta.Corriente, Compra(abono, recibo.Fecha), Pesos(recibo.Total));
            yield return new(TipoDeCuenta.Corriente, "Había pagado", Pesos(abono.YaPagado));
            yield return new(TipoDeCuenta.Principal, ConMetodo("Abono", recibo.Metodo!), Pesos(recibo.Pagado));
        }
        else
        {
            yield return new(TipoDeCuenta.Principal, "Total", Pesos(recibo.Total));
            if (recibo.Metodo is { } metodo)
            {
                string? anulado = recibo.PagoAnulado is { } cuando ? $"Ese abono se anuló el {Dia(cuando)}." : null;
                string pago = ConMetodo(recibo.Saldo > 0m ? "Abonó" : "Pagó", metodo);
                yield return new(TipoDeCuenta.Pago, pago, Pesos(recibo.Pagado), anulado);
            }
        }

        if (recibo.Saldo > 0m)
        {
            string? plazo = recibo.FechaAcordada is { } fecha ? $"Para pagar el {Dia(fecha.ToDateTime(TimeOnly.MinValue))}" : null;
            yield return new(TipoDeCuenta.Deuda, "Queda debiendo", Pesos(recibo.Saldo), plazo);
        }
        else if (recibo.Abono is not null)
        {
            yield return new(TipoDeCuenta.Deuda, "Venta pagada", string.Empty);
        }
    }

    private static string ConMetodo(string pago, string metodo) =>
        TextoDelPdf.Dibujable(metodo) is { } nombre ? $"{pago} {FormaDePagoEnTexto.ConQue(nombre)}" : pago;

    // Con el año solo si no es el del abono, que ya está escrito arriba.
    private static string Compra(AbonoDelRecibo abono, DateTime fecha)
    {
        string dia = abono.FechaDeLaVenta.Year == fecha.Year
            ? abono.FechaDeLaVenta.ToString("d 'de' MMMM", Colombia)
            : Dia(abono.FechaDeLaVenta);
        return $"Compra del {dia} (venta N°\u00A0{abono.NumeroDeVenta})";
    }

    private static string Dia(DateTime fecha) => fecha.ToString("d 'de' MMMM 'de' yyyy", Colombia);

    // En Ajustes se escribe libre: si ya empieza con letras ("NIT 900...", "WhatsApp 300..."), trae su propio rótulo.
    private static string? ConRotulo(string rotulo, string? dato) =>
        TextoDelPdf.Dibujable(dato) is not { } texto ? null : char.IsLetter(texto[0]) ? texto : $"{rotulo} {texto}";
}
