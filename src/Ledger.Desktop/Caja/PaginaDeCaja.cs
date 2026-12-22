using System.Windows;
using System.Windows.Controls;

namespace Ledger.Desktop.Caja;

// Una página de Caja, que sabe si la ventana es pequeña para apretar un poco lo que muestra.
public class PaginaDeCaja : Page
{
    private const double AnchoCompleto = 940;

    public static readonly DependencyProperty EstrechaProperty = DependencyProperty.Register(
        nameof(Estrecha), typeof(bool), typeof(PaginaDeCaja), new PropertyMetadata(false));

    public PaginaDeCaja() => SizeChanged += (_, e) => Estrecha = e.NewSize.Width < AnchoCompleto;

    public bool Estrecha
    {
        get => (bool)GetValue(EstrechaProperty);
        set => SetValue(EstrechaProperty, value);
    }
}
