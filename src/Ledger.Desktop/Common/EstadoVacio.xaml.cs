using System.Windows;
using Wpf.Ui.Controls;

namespace Ledger.Desktop.Common;

// Lo que se ve cuando una lista o un panel no tiene nada: un símbolo y un mensaje.
public partial class EstadoVacio
{
    public static readonly DependencyProperty MensajeProperty = DependencyProperty.Register(
        nameof(Mensaje), typeof(string), typeof(EstadoVacio), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty IconoProperty = DependencyProperty.Register(
        nameof(Icono), typeof(SymbolRegular), typeof(EstadoVacio), new PropertyMetadata(SymbolRegular.Box24));

    public EstadoVacio() => InitializeComponent();

    public string Mensaje
    {
        get => (string)GetValue(MensajeProperty);
        set => SetValue(MensajeProperty, value);
    }

    public SymbolRegular Icono
    {
        get => (SymbolRegular)GetValue(IconoProperty);
        set => SetValue(IconoProperty, value);
    }
}
