using System.Windows;
using System.Windows.Controls;
using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Caja;

// No es abstracta porque el XAML no deja ponerle x:Name a una que lo sea.
public class PaginaDeCaja : Page
{
    private const double AnchoCompleto = 940;

    public static readonly DependencyProperty EstrechaProperty = DependencyProperty.Register(
        nameof(Estrecha), typeof(bool), typeof(PaginaDeCaja), new PropertyMetadata(false));

    public PaginaDeCaja()
    {
        SizeChanged += (_, e) => Estrecha = e.NewSize.Width < AnchoCompleto;
        VolverALaPagina.Conectar(this, () => RevisarElDiaAsync());
    }

    public bool Estrecha
    {
        get => (bool)GetValue(EstrechaProperty);
        set => SetValue(EstrechaProperty, value);
    }

    protected virtual Task RevisarElDiaAsync() => Task.CompletedTask;
}
