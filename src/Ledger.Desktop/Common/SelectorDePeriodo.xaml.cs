using System.Windows;

namespace Ledger.Desktop.Common;

public partial class SelectorDePeriodo
{
    public static readonly DependencyProperty ALaIzquierdaProperty =
        DependencyProperty.Register(nameof(ALaIzquierda), typeof(UIElement), typeof(SelectorDePeriodo));

    public SelectorDePeriodo() => InitializeComponent();

    public UIElement? ALaIzquierda
    {
        get => (UIElement?)GetValue(ALaIzquierdaProperty);
        set => SetValue(ALaIzquierdaProperty, value);
    }
}
