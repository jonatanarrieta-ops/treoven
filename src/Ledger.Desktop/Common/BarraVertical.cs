namespace Ledger.Desktop.Common;

// Una barra de GraficoDeBarras. Parte: de 0 a 1, frente a la más alta. El alto mínimo evita que desaparezca un valor muy
// pequeño junto a uno enorme. El nombre dice completo lo que la etiqueta abrevia o calla ("Sábado 19 de diciembre" y "19").
public sealed record BarraVertical(
    string Etiqueta, string Nombre, string Valor, double Parte, double AltoMinimo, bool Negativa = false, bool Tenue = false)
{
    public string Lectura => $"{Nombre}: {Valor}";
}
