using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Ledger.Desktop.Common;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Tests.Ventas.Lista;
using Ledger.Desktop.Ventas;
using Ledger.Desktop.Ventas.Clientes;

namespace Ledger.Desktop.Tests.Ventas.Clientes;

// Lo que las pruebas tocan y miran en la pantalla de clientes.
internal static class PantallaDeClientes
{
    public static void Abrir(
        AplicacionDePrueba aplicacion,
        ClientesFalsos clientes,
        HistorialFalso historial,
        Action<Frame, ClientesViewModel> prueba,
        double ancho,
        double alto) => aplicacion.Ejecutar(() =>
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var reloj = new RelojFijo(DatosDeClientes.Ahora);
        var editor = new EditorDeClienteViewModel(
            clientes, historial, new DialogosFalsos(), new NavegadorFalso(), new VentaPorAbrir(), reloj);
        var vm = new ClientesViewModel(clientes, editor, reloj);
        var marco = new Frame { NavigationUIVisibility = System.Windows.Navigation.NavigationUIVisibility.Hidden, Width = ancho };
        var ventana = new Window { Content = marco, Width = ancho + 40, Height = alto };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            marco.Navigate(new ClientesPage(vm));
            AplicacionDePrueba.Esperar();
            prueba(marco, vm);
        }
        finally
        {
            ventana.Close();
        }
    });

    public static Button LaElegida(Frame marco, TarjetaDeCliente cliente)
    {
        var tarjeta = Tarjetas(marco).SingleOrDefault(t => ((TarjetaDeCliente)t.DataContext).Cliente.Id == cliente.Cliente.Id);
        EstaALaVista(marco, tarjeta.ShouldNotBeNull()).ShouldBeTrue();
        return tarjeta!;
    }

    public static bool EstaALaVista(Frame marco, Button tarjeta)
    {
        double arriba = tarjeta.TranslatePoint(default, ListaDe(marco)).Y;
        return arriba >= -1 && arriba + tarjeta.ActualHeight <= ListaDe(marco).ActualHeight + 1;
    }

    public static void NadaSeSale(FrameworkElement marco)
    {
        foreach (var texto in Textos(marco).Where(t => t.IsVisible && t.Text.Length > 0))
        {
            var fin = texto.TranslatePoint(new Point(texto.ActualWidth, texto.ActualHeight), marco);
            fin.X.ShouldBeLessThanOrEqualTo(marco.ActualWidth, texto.Text);
            fin.Y.ShouldBeLessThanOrEqualTo(marco.ActualHeight, texto.Text);
            (texto.ActualWidth >= AnchoNatural(texto) - 0.5 || texto.TextTrimming != TextTrimming.None || texto.TextWrapping != TextWrapping.NoWrap)
                .ShouldBeTrue($"Cortado sin puntos: {texto.Text}");
        }
    }

    public static void SeVeCompleto(DependencyObject raiz, string cifra)
    {
        var textos = Textos(raiz).Where(t => t.IsVisible && t.Text == cifra).ToList();
        textos.ShouldNotBeEmpty(cifra);
        textos.ShouldAllBe(t => t.ActualWidth >= AnchoNatural(t) - 0.5, cifra);
    }

    public static double AnchoNatural(TextBlock texto)
    {
        var copia = new TextBlock
        {
            Text = texto.Text, FontFamily = texto.FontFamily, FontSize = texto.FontSize, FontWeight = texto.FontWeight,
        };
        copia.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return copia.DesiredSize.Width;
    }

    public static void Tocar(Button boton)
    {
        boton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        boton.Command?.Execute(boton.CommandParameter);
        AplicacionDePrueba.Esperar();
    }

    public static void Deslizar(Frame marco, double hasta)
    {
        Barra(marco).ScrollToVerticalOffset(hasta);
        AplicacionDePrueba.Esperar();
    }

    public static bool Presionar(Frame marco, Key tecla)
    {
        var tecleo = new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(marco)!, 0, tecla)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent,
        };
        marco.RaiseEvent(tecleo);
        AplicacionDePrueba.Esperar();
        return tecleo.Handled;
    }

    public static ListaDeFichas ListaDe(Frame marco) => Descendientes<ListaDeFichas>(marco).Single();

    public static ScrollViewer Barra(Frame marco) => Descendientes<ScrollViewer>(ListaDe(marco)).First();

    public static PanelDeCliente Panel(Frame marco) => Descendientes<PanelDeCliente>(marco).Single();

    public static List<Button> Tarjetas(Frame marco) =>
        [.. Botones(ListaDe(marco)).Where(b => b.DataContext is TarjetaDeCliente)];

    public static IEnumerable<Button> Botones(DependencyObject raiz) => Descendientes<Button>(raiz);

    public static IEnumerable<TextBlock> Textos(DependencyObject raiz) => Descendientes<TextBlock>(raiz);

    public static IEnumerable<T> Descendientes<T>(DependencyObject raiz) =>
        Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(raiz))
            .Select(i => VisualTreeHelper.GetChild(raiz, i))
            .SelectMany(h => h is T encontrado ? Descendientes<T>(h).Prepend(encontrado) : Descendientes<T>(h));
}
