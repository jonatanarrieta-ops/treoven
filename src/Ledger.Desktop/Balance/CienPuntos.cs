using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Media;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Balance;

// Cien puntos, uno por peso, con los que ganó o perdió pintados. Es un solo dibujo y no cien controles.
public sealed class CienPuntos : FrameworkElement
{
    public const int PorFila = 20;
    public const int Filas = 5;
    private const double Separacion = 3;

    public static readonly DependencyProperty PesosProperty = Registrar(nameof(Pesos), 0);
    public static readonly DependencyProperty LecturaProperty = Registrar(nameof(Lectura), string.Empty);
    public static readonly DependencyProperty BrochaProperty = Registrar<Brush?>(nameof(Brocha), Brushes.SteelBlue);
    public static readonly DependencyProperty BrochaVaciosProperty = Registrar<Brush?>(nameof(BrochaVacios), Brushes.LightGray);

    // De 0 a 100.
    public int Pesos
    {
        get => (int)GetValue(PesosProperty);
        set => SetValue(PesosProperty, value);
    }

    public string Lectura
    {
        get => (string)GetValue(LecturaProperty);
        set => SetValue(LecturaProperty, value);
    }

    public Brush? Brocha
    {
        get => (Brush?)GetValue(BrochaProperty);
        set => SetValue(BrochaProperty, value);
    }

    public Brush? BrochaVacios
    {
        get => (Brush?)GetValue(BrochaVaciosProperty);
        set => SetValue(BrochaVaciosProperty, value);
    }

    // Lo que pide es todo el ancho; el alto sale del tamaño de los puntos.
    protected override Size MeasureOverride(Size availableSize)
    {
        double ancho = double.IsFinite(availableSize.Width) ? availableSize.Width : 0;
        return new Size(ancho, (Filas * Diametro(ancho)) + ((Filas - 1) * Separacion));
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        double diametro = Diametro(ActualWidth);
        double radio = diametro / 2;
        for (int i = 0; i < PorFila * Filas; i++)
        {
            var centro = new Point(
                radio + (i % PorFila * (diametro + Separacion)), radio + (i / PorFila * (diametro + Separacion)));
            drawingContext.DrawEllipse(i < Pesos ? Brocha : BrochaVacios, null, centro, radio, radio);
        }
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new ImagenLeida(this, () => Lectura);

    private static double Diametro(double ancho) => Math.Max(0, (ancho - ((PorFila - 1) * Separacion)) / PorFila);

    private static DependencyProperty Registrar<T>(string nombre, T valorPorDefecto) =>
        DependencyProperty.Register(
            nombre,
            typeof(T),
            typeof(CienPuntos),
            new FrameworkPropertyMetadata(valorPorDefecto, FrameworkPropertyMetadataOptions.AffectsRender));
}
