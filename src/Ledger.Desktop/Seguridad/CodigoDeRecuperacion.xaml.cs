using System.Windows;

namespace Ledger.Desktop.Seguridad;

public partial class CodigoDeRecuperacion
{
    public const string AdvertenciaSinAnotar =
        "Todavía no ha anotado el código de recuperación y no se volverá a mostrar. Si cierra, podrá generar otro " +
        "en Ajustes, en Seguridad.";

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
