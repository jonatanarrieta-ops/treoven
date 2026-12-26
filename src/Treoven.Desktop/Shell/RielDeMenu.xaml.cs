using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Treoven.Desktop.Shell;

public partial class RielDeMenu
{
    private const double AltoCompleto = 555;

    public static readonly DependencyProperty BajoProperty = DependencyProperty.Register(
        nameof(Bajo), typeof(bool), typeof(RielDeMenu), new PropertyMetadata(false));

    public RielDeMenu()
    {
        InitializeComponent();
        SizeChanged += (_, e) => Bajo = e.NewSize.Height < AltoCompleto;
    }

    public bool Bajo
    {
        get => (bool)GetValue(BajoProperty);
        set => SetValue(BajoProperty, value);
    }

    // El ScrollViewer se queda con las flechas aunque no haya nada que desplazar, y por eso se atienden antes que él.
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Key is Key.Up or Key.Down && e.OriginalSource is UIElement opcion)
        {
            var direccion = e.Key == Key.Up ? FocusNavigationDirection.Up : FocusNavigationDirection.Down;
            opcion.MoveFocus(new TraversalRequest(direccion));
            e.Handled = true;
        }
    }

    // Se usa Click y no Checked, porque en una página interior la opción ya está marcada y tocarla debe volver a la suya.
    private void AlElegirOpcion(object sender, RoutedEventArgs e)
    {
        var boton = (BotonDelRiel)sender;
        // El clic lo marca aunque después se decida no salir de la página.
        boton.GetBindingExpression(ToggleButton.IsCheckedProperty)?.UpdateTarget();
        ((MainWindowViewModel)DataContext).ElegirCommand.Execute(((OpcionDeMenu)boton.DataContext).Pagina);
    }
}
