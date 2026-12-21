using System.Windows;

namespace Ledger.Desktop.Common;

// Lo que se ve cuando una lista o un panel no tiene nada: el isotipo de la marca y un mensaje.
public partial class EstadoVacio
{
    public static readonly DependencyProperty MensajeProperty = DependencyProperty.Register(
        nameof(Mensaje), typeof(string), typeof(EstadoVacio), new PropertyMetadata(string.Empty));

    public EstadoVacio() => InitializeComponent();

    public string Mensaje
    {
        get => (string)GetValue(MensajeProperty);
        set => SetValue(MensajeProperty, value);
    }
}
