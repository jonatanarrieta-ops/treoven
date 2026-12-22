using System.Windows;

namespace Ledger.Desktop.Seguridad;

// El código que se muestra una sola vez y la casilla con la que se confirma que ya se anotó.
public partial class CodigoDeRecuperacion
{
    public static readonly DependencyProperty CodigoProperty = DependencyProperty.Register(
        nameof(Codigo), typeof(string), typeof(CodigoDeRecuperacion), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty AnotadoProperty = DependencyProperty.Register(
        nameof(Anotado),
        typeof(bool),
        typeof(CodigoDeRecuperacion),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public CodigoDeRecuperacion() => InitializeComponent();

    public string Codigo
    {
        get => (string)GetValue(CodigoProperty);
        set => SetValue(CodigoProperty, value);
    }

    public bool Anotado
    {
        get => (bool)GetValue(AnotadoProperty);
        set => SetValue(AnotadoProperty, value);
    }
}
