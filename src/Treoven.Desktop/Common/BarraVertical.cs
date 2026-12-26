namespace Treoven.Desktop.Common;

public sealed record BarraVertical(
    string Etiqueta, string Nombre, string Valor, double Parte, double AltoMinimo, bool Tenue = false)
{
    public string Lectura => $"{Nombre}: {Valor}";
}
