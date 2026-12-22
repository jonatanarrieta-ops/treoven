using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Ledger.Desktop.Caja;

// La gaveta con los billetes y las monedas, y cuántos hay de cada uno. Su DataContext es un CerrarCajaViewModel.
public partial class CajonDeEfectivo
{
    // El de la ventana de cerrar cuando el programa mide 1100 x 700 pasa de este ancho; a 900 x 600, no.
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

    // El cursor va a la primera casilla que no se entiende o, si todas se entienden, a la primera.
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

    // El primer clic selecciona lo que tiene, para reemplazarlo al escribir. El segundo ya pone el cursor.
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

    // Las flechas suman y restan. La cantidad queda seleccionada: el número que se escriba la reemplaza.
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
