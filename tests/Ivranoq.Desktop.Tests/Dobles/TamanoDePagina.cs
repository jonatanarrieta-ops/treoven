using System.Windows;

namespace Ivranoq.Desktop.Tests.Dobles;

internal static class TamanoDePagina
{
    // Lo que le queda a la página en la ventana de 1100 × 700 y en la más chica: 900 de ancho y el alto de una pantalla de
    // 1366 × 768 al 125 %, que son 566.
    public const double AnchoGrande = 1016;
    public const double AltoGrande = 668;
    public const double AnchoChico = 816;
    public const double AltoChico = 534;

    // Con una ventana de 600. Lo que cabe sin deslizar cabe desde aquí; en una más baja se desliza.
    public const double AltoSinDeslizar = 568;

    public static readonly Size Grande = new(AnchoGrande, AltoGrande);
    public static readonly Size Chica = new(AnchoChico, AltoChico);
    public static readonly Size ChicaSinDeslizar = new(AnchoChico, AltoSinDeslizar);
}
