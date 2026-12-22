using System.Windows;
using System.Windows.Controls;

namespace Ledger.Desktop.Common;

// Un texto que se ve completo no necesita repetirse en su ayuda flotante, que además tapa lo que tiene debajo.
public static class AyudaDeTexto
{
    // Lo que WPF redondea al ubicar un texto que sí cabe.
    private const double Holgura = 0.5;

    public static readonly DependencyProperty SoloSiSeCortaProperty = DependencyProperty.RegisterAttached(
        "SoloSiSeCorta", typeof(bool), typeof(AyudaDeTexto), new PropertyMetadata(false, AlCambiar));

    public static bool GetSoloSiSeCorta(TextBlock texto)
    {
        ArgumentNullException.ThrowIfNull(texto);
        return (bool)texto.GetValue(SoloSiSeCortaProperty);
    }

    public static void SetSoloSiSeCorta(TextBlock texto, bool valor)
    {
        ArgumentNullException.ThrowIfNull(texto);
        texto.SetValue(SoloSiSeCortaProperty, valor);
    }

    private static void AlCambiar(DependencyObject elemento, DependencyPropertyChangedEventArgs e)
    {
        var texto = (TextBlock)elemento;
        texto.ToolTipOpening -= AlAbrirse;
        if ((bool)e.NewValue)
        {
            texto.ToolTipOpening += AlAbrirse;
        }
    }

    // Darla por atendida evita que se muestre.
    private static void AlAbrirse(object sender, ToolTipEventArgs e) => e.Handled |= !EstaRecortado((TextBlock)sender);

    // WPF no dice si un texto termina en puntos: se compara con lo que mediría sin límite de ancho.
    private static bool EstaRecortado(TextBlock texto)
    {
        var completo = new TextBlock
        {
            Text = texto.Text,
            FontFamily = texto.FontFamily,
            FontSize = texto.FontSize,
            FontStyle = texto.FontStyle,
            FontWeight = texto.FontWeight,
        };
        completo.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return completo.DesiredSize.Width > texto.ActualWidth + Holgura;
    }
}
