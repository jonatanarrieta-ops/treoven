using System.Windows;

namespace Ledger.Desktop.Balance;

// Qué se vendió, cómo lo pagaron y por dónde, cada uno con sus barras. Se enlaza a BalanceViewModel.
public partial class BarrasDelBalance
{
    // Por debajo de este ancho, en un tercio no caben el nombre y el monto.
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
