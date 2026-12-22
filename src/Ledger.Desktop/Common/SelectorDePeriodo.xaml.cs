using System.Windows;

namespace Ledger.Desktop.Common;

// La lista de periodos y las dos fechas a mano. Su DataContext es un PeriodoElegido.
public partial class SelectorDePeriodo
{
    public static readonly DependencyProperty AntesProperty =
        DependencyProperty.Register(nameof(Antes), typeof(UIElement), typeof(SelectorDePeriodo));

    public SelectorDePeriodo() => InitializeComponent();

    // Opcional: lo que va a la izquierda, por ejemplo los filtros de la página.
    public UIElement? Antes
    {
        get => (UIElement?)GetValue(AntesProperty);
        set => SetValue(AntesProperty, value);
    }
}
