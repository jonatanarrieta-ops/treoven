using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Ledger.Desktop.Caja;

public partial class CajonDeEfectivo
{
    // En la ventana de cerrar se pasa de este ancho con el programa a 1100 x 700; a 900 x 600, no.
    private const double AnchoCompleto = 640;

    public static readonly DependencyProperty EstrechoProperty = DependencyProperty.Register(
        nameof(Estrecho), typeof(bool), typeof(CajonDeEfectivo), new PropertyMetadata(false));

    public CajonDeEfectivo()
    {
        InitializeComponent();
        SizeChanged += (_, e) => Estrecho = e.NewSize.Width < AnchoCompleto;
    }

    public bool Estrecho
    {
        get => (bool)GetValue(EstrechoProperty);
        set => SetValue(EstrechoProperty, value);
    }

    public void Enfocar()
    {
        UpdateLayout();
        var casillas = Billetes.Items.Cast<Denominacion>().Concat(Monedas.Items.Cast<Denominacion>()).ToList();
        var casilla = casillas.Find(c => !c.SeEntiende) ?? casillas[0];
        var hueco = Billetes.ItemContainerGenerator.ContainerFromItem(casilla)
            ?? Monedas.ItemContainerGenerator.ContainerFromItem(casilla);
        ((UIElement)hueco).MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        (Keyboard.FocusedElement as TextBox)?.SelectAll();
    }

    private void AlHacerClicEnUnaCasilla(object sender, MouseButtonEventArgs e)
    {
        var campo = (TextBox)sender;
        if (campo.IsKeyboardFocused)
        {
            return;
        }

        campo.Focus();
        campo.SelectAll();
        e.Handled = true;
    }

    private void AlPresionarEnUnaCasilla(object sender, KeyEventArgs e)
    {
        var campo = (TextBox)sender;
        var casilla = (Denominacion)campo.DataContext;
        if (Keyboard.Modifiers != ModifierKeys.None || e.Key is not (Key.Up or Key.Down))
        {
            return;
        }

        (e.Key == Key.Up ? casilla.MasCommand : casilla.MenosCommand).Execute(null);
        campo.SelectAll();
        e.Handled = true;
    }
}
