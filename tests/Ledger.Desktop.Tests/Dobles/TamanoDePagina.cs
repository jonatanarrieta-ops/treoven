using System.Windows;

namespace Ledger.Desktop.Tests.Dobles;

internal static class TamanoDePagina
{
    // Lo que le queda a la página en ventanas de 1100 × 700 y de 900 × 600.
    public const double AnchoGrande = 1016;
    public const double AltoGrande = 668;
    public const double AnchoChico = 816;
    public const double AltoChico = 568;

    public static readonly Size Grande = new(AnchoGrande, AltoGrande);
    public static readonly Size Chica = new(AnchoChico, AltoChico);
}
