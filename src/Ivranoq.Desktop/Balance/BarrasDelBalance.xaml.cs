using System.Windows;

namespace Ivranoq.Desktop.Balance;

public partial class BarrasDelBalance
{
    private const double AnchoParaTresColumnas = 860;

    public static readonly DependencyProperty EnDosColumnasProperty = DependencyProperty.Register(
        nameof(EnDosColumnas), typeof(bool), typeof(BarrasDelBalance), new PropertyMetadata(false));

    public BarrasDelBalance()
    {
        InitializeComponent();
        SizeChanged += (_, e) => EnDosColumnas = e.NewSize.Width < AnchoParaTresColumnas;
    }

    public bool EnDosColumnas
    {
        get => (bool)GetValue(EnDosColumnasProperty);
        set => SetValue(EnDosColumnasProperty, value);
    }
}
