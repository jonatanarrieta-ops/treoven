using System.Windows;

namespace Ledger.Desktop.Common;

// El cuadro que identifica al negocio: su logo o, si no tiene, sus iniciales.
public partial class EmblemaDelNegocio
{
    public static readonly DependencyProperty LadoProperty = DependencyProperty.Register(
        nameof(Lado), typeof(double), typeof(EmblemaDelNegocio), new PropertyMetadata(40d, AlCambiarLado));

    public EmblemaDelNegocio()
    {
        InitializeComponent();
        Dimensionar();
    }

    public double Lado
    {
        get => (double)GetValue(LadoProperty);
        set => SetValue(LadoProperty, value);
    }

    private static void AlCambiarLado(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((EmblemaDelNegocio)d).Dimensionar();

    // Todas las medidas son proporciones del lado, para que se vea igual en cualquier tamaño.
    private void Dimensionar()
    {
        Width = Lado;
        Height = Lado;
        var esquinas = new CornerRadius(Lado * 0.275);
        FondoIniciales.CornerRadius = esquinas;
        FondoLogo.CornerRadius = esquinas;
        ImagenLogo.Margin = new Thickness(Lado * 0.1);
        TextoIniciales.FontSize = Lado * 0.4;
    }
}
