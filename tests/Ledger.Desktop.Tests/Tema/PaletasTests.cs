using System.Windows.Media;
using Ledger.Desktop.Tema;
using Ledger.Domain.Configuracion;

namespace Ledger.Desktop.Tests.Tema;

public class PaletasTests
{
    [Fact]
    public void Todas_TieneUnaEntradaPorCadaPaleta() =>
        Paletas.Todas.Select(p => p.Paleta).ShouldBe(Enum.GetValues<Paleta>());

    [Fact]
    public void De_UnaDesconocida_DaPetroleo() => Paletas.De((Paleta)99).Paleta.ShouldBe(Paleta.Petroleo);

    [Fact]
    public void Todas_CumplenElContraste()
    {
        foreach (var p in Paletas.Todas)
        {
            Contraste(Colors.White, p.Principal).ShouldBeGreaterThanOrEqualTo(4.5, p.Nombre);
            Contraste(p.Oscuro, p.Suave).ShouldBeGreaterThanOrEqualTo(4.5, p.Nombre);
            Contraste(p.Claro, Colors.White).ShouldBeGreaterThanOrEqualTo(3.0, p.Nombre);
        }
    }

    // Razón de contraste de WCAG 2.1.
    internal static double Contraste(Color a, Color b)
    {
        double la = Luminancia(a);
        double lb = Luminancia(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private static double Luminancia(Color color)
    {
        static double Lineal(byte canal)
        {
            double c = canal / 255.0;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Lineal(color.R)) + (0.7152 * Lineal(color.G)) + (0.0722 * Lineal(color.B));
    }
}
