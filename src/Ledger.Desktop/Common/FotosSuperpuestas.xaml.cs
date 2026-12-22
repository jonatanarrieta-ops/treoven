using System.Windows;

namespace Ledger.Desktop.Common;

// Las primeras fotos de una venta o de una compra, una encima de otra.
public partial class FotosSuperpuestas
{
    public static readonly DependencyProperty FotosProperty = DependencyProperty.Register(
        nameof(Fotos), typeof(IEnumerable<FotoDeMuestra>), typeof(FotosSuperpuestas));

    public FotosSuperpuestas() => InitializeComponent();

    public IEnumerable<FotoDeMuestra>? Fotos
    {
        get => (IEnumerable<FotoDeMuestra>?)GetValue(FotosProperty);
        set => SetValue(FotosProperty, value);
    }
}
