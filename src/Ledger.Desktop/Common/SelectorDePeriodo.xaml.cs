using System.Windows;

namespace Ledger.Desktop.Common;

public partial class SelectorDePeriodo
{
    public static readonly DependencyProperty AntesProperty =
        DependencyProperty.Register(nameof(Antes), typeof(UIElement), typeof(SelectorDePeriodo));

    public SelectorDePeriodo() => InitializeComponent();

    public UIElement? Antes
    {
        get => (UIElement?)GetValue(AntesProperty);
        set => SetValue(AntesProperty, value);
    }
}
