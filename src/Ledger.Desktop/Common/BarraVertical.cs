namespace Ledger.Desktop.Common;

// Una barra ya medida para GraficoDeBarras. El nombre dice completo lo que la etiqueta abrevia o calla ("Sábado 19 de
// diciembre" y "19").
public sealed record BarraVertical(
    string Etiqueta, string Nombre, string Valor, double Alto, bool Negativa = false, bool Tenue = false)
{
    public string Lectura => $"{Nombre}: {Valor}";

    // Un valor muy pequeño junto a uno enorme no desaparece: conserva el alto mínimo.
    public static double Medir(decimal valor, decimal maximo, double altoMaximo, double altoMinimo) =>
        Math.Max(altoMinimo, (double)(valor / maximo) * altoMaximo);
}
