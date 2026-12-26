namespace Treoven.Domain.Common;

// Cantidad y precio pueden ser válidos por separado y pasarse del tope al multiplicarlos o sumarlos.
internal static class TopeDeRegistro
{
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
