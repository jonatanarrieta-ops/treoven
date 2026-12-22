namespace Ledger.Domain.Ventas;

// Antigüedad de lo que debe un cliente.
public static class Cartera
{
    public const int DiasDeVencimiento = 30;

    // Se cuenta desde lo más reciente: un abono anterior a la venta con saldo más antigua es de una deuda ya cerrada.
    public static int DiasSinAbonar(DateTime ventaConSaldoMasAntigua, DateTime? ultimoAbono, DateOnly hoy)
    {
        var desde = ultimoAbono > ventaConSaldoMasAntigua ? ultimoAbono.Value : ventaConSaldoMasAntigua;
        return Math.Max(0, hoy.DayNumber - DateOnly.FromDateTime(desde).DayNumber);
    }

    public static bool EstaVencida(int diasSinAbonar) => diasSinAbonar > DiasDeVencimiento;
}
