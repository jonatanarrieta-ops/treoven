namespace Ledger.Domain.Common;

// Cada cifra puede caber por su lado y no el resultado: ni una línea ni el total pasan de Money.MaximoRegistrable. Es la
// misma regla para una compra y para una venta.
internal static class TopeDeRegistro
{
    // Operacion es "compra" o "venta"; lo que hay que revisar cierra el error del total.
    public static Resultado Validar(
        string operacion, IReadOnlyList<(string Producto, Money Valor)> lineas, Money cargos, string queRevisar)
    {
        foreach (var (producto, valor) in lineas)
        {
            if (valor > Money.MaximoRegistrable)
            {
                return Resultado.Fallo($"El valor de \"{producto}\" es demasiado grande. Revise la cantidad y el precio de {operacion}.");
            }
        }

        return lineas.Aggregate(cargos, (total, l) => total + l.Valor) > Money.MaximoRegistrable
            ? Resultado.Fallo($"El total de la {operacion} es demasiado grande. Revise {queRevisar}.")
            : Resultado.Exito();
    }
}
