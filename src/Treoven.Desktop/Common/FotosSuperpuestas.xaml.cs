using System.Windows;

namespace Treoven.Desktop.Common;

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
