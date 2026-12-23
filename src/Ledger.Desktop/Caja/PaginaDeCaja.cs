using System.Windows;
using System.Windows.Controls;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Caja;

// Una página de Caja: sabe si la ventana es pequeña, para apretar un poco lo que muestra, y si el día cambió con el programa
// abierto, para volver a leer. No es abstracta porque el XAML no deja ponerle x:Name a una que lo sea.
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

    // Se llama al volver a la ventana o a la página: si ya es otro día, se lee otra vez.
    protected virtual Task RevisarElDiaAsync() => Task.CompletedTask;
}
