using System.Globalization;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Ventas.Clientes;

// Un cliente como se lee en su tarjeta: cuánto debe, cuánto lleva pagado y hace cuánto no abona.
public sealed record TarjetaDeCliente(
    ClienteConSaldo Cliente,
    string Iniciales,
    string Antiguedad,
    string Debe,
    int Avance,
    string Pagado,
    string Nota,
    bool NotaEnRojo)
{
    private static readonly CultureInfo Colombia = CultureInfo.GetCultureInfo("es-CO");

    public bool TieneDeuda => Cliente.Deuda is not null;

    // Lo que dice un lector de pantalla al recorrer las tarjetas.
    public string Lectura => TieneDeuda
        ? $"{Cliente.Nombre}, debe {Debe}, {EnMinuscula(Pagado)}, {EnMinuscula(Nota)}"
        : $"{Cliente.Nombre}, {EnMinuscula(Debe)}, {EnMinuscula(Nota)}";

    public static TarjetaDeCliente De(ClienteConSaldo cliente, DateOnly hoy)
    {
        ArgumentNullException.ThrowIfNull(cliente);

        string iniciales = Domain.Configuracion.Iniciales.De(cliente.Nombre);
        string antiguedad = DesdeCuando(cliente, hoy);
        if (cliente.Deuda is not { } deuda)
        {
            return new TarjetaDeCliente(cliente, iniciales, antiguedad, "No debe", 100, string.Empty, NotaSinDeuda(cliente, hoy), false);
        }

        var (nota, enRojo) = NotaDeLaDeuda(deuda, hoy);
        return new TarjetaDeCliente(
            cliente,
            iniciales,
            antiguedad,
            FormatoMoneda.Formatear(deuda.Saldo),
            deuda.PorcentajePagado,
            $"Pagó {deuda.PorcentajePagado} %",
            nota,
            enRojo);
    }

    private static string DesdeCuando(ClienteConSaldo cliente, DateOnly hoy)
    {
        string mes = cliente.ClienteDesde.ToString(cliente.ClienteDesde.Year == hoy.Year ? "MMMM" : "MMMM 'de' yyyy", Colombia);
        return cliente.Compras switch
        {
            0 => $"Cliente desde {mes}",
            1 => $"Cliente desde {mes} · 1 compra",
            int n => $"Cliente desde {mes} · {n} compras",
        };
    }

    private static string NotaSinDeuda(ClienteConSaldo cliente, DateOnly hoy) =>
        cliente.UltimaCompra is { } ultima ? $"Última compra: {DiaEnMedio(ultima, hoy)}" : "Sin compras";

    // Vale la primera que aplique. Lo vencido va antes, para que toda tarjeta contada como vencida se vea en rojo.
    private static (string Nota, bool EnRojo) NotaDeLaDeuda(DeudaDeCliente deuda, DateOnly hoy) => deuda switch
    {
        { Vencida: true } => ($"Hace {deuda.DiasSinAbonar} días sin abonar", true),
        { FechaAcordada: { } fecha } when fecha < hoy => ($"Quedó de pagar el {FechasEnTexto.DiaCorto(fecha, hoy)}", true),
        { FechaAcordada: { } fecha } => ($"Promete: {FechasEnTexto.DiaCorto(fecha, hoy)}", false),
        { UltimoAbono: { } abono } => ($"Último abono: {DiaEnMedio(abono, hoy)}", false),
        { DiasSinAbonar: 0 } => ("Compró hoy", false),
        { DiasSinAbonar: 1 } => ("Hace 1 día sin abonar", false),
        _ => ($"Hace {deuda.DiasSinAbonar} días sin abonar", false),
    };

    // "hoy" y "ayer" van a mitad de la frase.
    private static string DiaEnMedio(DateTime fecha, DateOnly hoy) =>
        EnMinuscula(FechasEnTexto.DiaBreve(DateOnly.FromDateTime(fecha), hoy));

    private static string EnMinuscula(string texto) => char.ToLower(texto[0], Colombia) + texto[1..];
}
