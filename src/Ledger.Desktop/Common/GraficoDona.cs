using System.Windows;
using System.Windows.Media;

namespace Ledger.Desktop.Common;

// Dona de dos partes (por ejemplo, ventas físicas contra virtuales). Se dibuja con WPF, sin bibliotecas de gráficos.
public sealed class GraficoDona : FrameworkElement
{
    public static readonly DependencyProperty ValorAProperty = Registrar(nameof(ValorA), 0d);
    public static readonly DependencyProperty ValorBProperty = Registrar(nameof(ValorB), 0d);
    public static readonly DependencyProperty BrochaAProperty = Registrar<Brush?>(nameof(BrochaA), Brushes.SteelBlue);
    public static readonly DependencyProperty BrochaBProperty = Registrar<Brush?>(nameof(BrochaB), Brushes.Orchid);
    public static readonly DependencyProperty BrochaVaciaProperty = Registrar<Brush?>(nameof(BrochaVacia), Brushes.Gainsboro);
    public static readonly DependencyProperty GrosorProperty = Registrar(nameof(Grosor), 22d);

    public double ValorA
    {
        get => (double)GetValue(ValorAProperty);
        set => SetValue(ValorAProperty, value);
    }

    public double ValorB
    {
        get => (double)GetValue(ValorBProperty);
        set => SetValue(ValorBProperty, value);
    }

    public Brush? BrochaA
    {
        get => (Brush?)GetValue(BrochaAProperty);
        set => SetValue(BrochaAProperty, value);
    }

    public Brush? BrochaB
    {
        get => (Brush?)GetValue(BrochaBProperty);
        set => SetValue(BrochaBProperty, value);
    }

    public Brush? BrochaVacia
    {
        get => (Brush?)GetValue(BrochaVaciaProperty);
        set => SetValue(BrochaVaciaProperty, value);
    }

    public double Grosor
    {
        get => (double)GetValue(GrosorProperty);
        set => SetValue(GrosorProperty, value);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);

        double lado = Math.Min(ActualWidth, ActualHeight);
        if (lado <= Grosor)
        {
            return;
        }

        var centro = new Point(ActualWidth / 2, ActualHeight / 2);
        double radio = (lado - Grosor) / 2;
        double total = Math.Max(0, ValorA) + Math.Max(0, ValorB);
        if (total <= 0)
        {
            drawingContext.DrawEllipse(null, new Pen(BrochaVacia, Grosor), centro, radio, radio);
            return;
        }

        double fraccionA = Math.Max(0, ValorA) / total;
        DibujarArco(drawingContext, centro, radio, 0, fraccionA, BrochaA);
        DibujarArco(drawingContext, centro, radio, fraccionA, 1, BrochaB);
    }

    private void DibujarArco(DrawingContext contexto, Point centro, double radio, double desde, double hasta, Brush? brocha)
    {
        double barrido = hasta - desde;
        if (barrido <= 0)
        {
            return;
        }

        var lapiz = new Pen(brocha, Grosor);
        if (barrido >= 0.9999)
        {
            contexto.DrawEllipse(null, lapiz, centro, radio, radio);
            return;
        }

        // Empieza arriba (las 12) y avanza en el sentido del reloj.
        Point PuntoEn(double fraccion)
        {
            double angulo = (fraccion * 2 * Math.PI) - (Math.PI / 2);
            return new Point(centro.X + (radio * Math.Cos(angulo)), centro.Y + (radio * Math.Sin(angulo)));
        }

        var geometria = new StreamGeometry();
        using (var trazo = geometria.Open())
        {
            trazo.BeginFigure(PuntoEn(desde), isFilled: false, isClosed: false);
            trazo.ArcTo(PuntoEn(hasta), new Size(radio, radio), 0, barrido > 0.5, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
        }

        geometria.Freeze();
        contexto.DrawGeometry(null, lapiz, geometria);
    }

    private static DependencyProperty Registrar<T>(string nombre, T valorPorDefecto) =>
        DependencyProperty.Register(
            nombre,
            typeof(T),
            typeof(GraficoDona),
            new FrameworkPropertyMetadata(valorPorDefecto, FrameworkPropertyMetadataOptions.AffectsRender));
}
