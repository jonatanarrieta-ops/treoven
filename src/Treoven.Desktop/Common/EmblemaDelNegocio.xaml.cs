using System.Windows;

namespace Treoven.Desktop.Common;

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
