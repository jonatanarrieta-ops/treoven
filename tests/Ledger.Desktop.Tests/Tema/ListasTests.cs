using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;
using Ledger.Desktop.Tema;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Domain.Configuracion;

namespace Ledger.Desktop.Tests.Tema;

[Collection(nameof(AplicacionDePrueba))]
public class ListasTests(AplicacionDePrueba aplicacion)
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FiltroDeLista_SeLeeEnLasSeisPaletas(bool elegido) => aplicacion.Ejecutar(() =>
    {
        var filtro = new RadioButton { Content = "Deben", IsChecked = elegido, Style = Estilo("FiltroDeLista") };
        var ventana = new Window { Content = new StackPanel { Children = { filtro } }, Width = 200, Height = 100 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            foreach (var p in Paletas.Todas)
            {
                new AplicadorDeTema().Aplicar(p.Paleta);
                AplicacionDePrueba.Esperar();

                var pildora = (Border)VisualTreeHelper.GetChild(filtro, 0);
                PaletasTests.Contraste(Color(filtro.Foreground), Color(pildora.Background))
                    .ShouldBeGreaterThanOrEqualTo(4.5, p.Nombre);
                if (elegido)
                {
                    Color(pildora.BorderBrush).ShouldBe(p.Principal, p.Nombre);
                    Color(pildora.Background).ShouldBe(p.Suave, p.Nombre);
                }
            }
        }
        finally
        {
            ventana.Close();
            new AplicadorDeTema().Aplicar(Paleta.Petroleo);
        }
    });

    [Theory]
    [InlineData("FiltroDeLista")]
    [InlineData("TarjetaDeLista")]
    public void ElFocoDeTeclado_SeVeEnLasSeisPaletas(string clave) => aplicacion.Ejecutar(() =>
    {
        var foco = (Style)Estilo(clave).Setters.OfType<Setter>()
            .Single(s => s.Property == FrameworkElement.FocusVisualStyleProperty).Value;
        var marco = new Control { Style = foco, Width = 100, Height = 40 };
        var ventana = new Window { Content = marco, Width = 200, Height = 100 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            var fondo = Color((Brush)System.Windows.Application.Current.FindResource("BrochaFondoContenido"));
            foreach (var p in Paletas.Todas)
            {
                new AplicadorDeTema().Aplicar(p.Paleta);
                AplicacionDePrueba.Esperar();

                var anillo = (Rectangle)VisualTreeHelper.GetChild(marco, 0);
                anillo.StrokeThickness.ShouldBe(2);
                PaletasTests.Contraste(Color(anillo.Stroke), fondo).ShouldBeGreaterThanOrEqualTo(3.0, p.Nombre);
            }
        }
        finally
        {
            ventana.Close();
            new AplicadorDeTema().Aplicar(Paleta.Petroleo);
        }
    });

    // El borde de la marca también sale al pasar el ratón: en Carbón, sin la franja, las dos se confundían.
    [Fact]
    public void TarjetaElegida_LlevaUnaFranjaQueLaDistingueEnLasSeisPaletas() => aplicacion.Ejecutar(() =>
    {
        var lista = new ListBox { Style = Estilo("ListaDeTarjetas"), ItemsSource = Enumerable.Range(1, 2).ToList(), SelectedIndex = 0 };
        var ventana = new Window { Content = lista, Width = 300, Height = 200 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            var superficie = Color((Brush)System.Windows.Application.Current.FindResource("BrochaSuperficie"));
            foreach (var p in Paletas.Todas)
            {
                new AplicadorDeTema().Aplicar(p.Paleta);
                AplicacionDePrueba.Esperar();

                var (elegida, otra) = (Marca(lista, 0), Marca(lista, 1));
                otra.IsVisible.ShouldBeFalse(p.Nombre);
                elegida.IsVisible.ShouldBeTrue(p.Nombre);
                elegida.BorderThickness.Left.ShouldBeGreaterThanOrEqualTo(elegida.BorderThickness.Right + 3, p.Nombre);
                Color(elegida.BorderBrush).ShouldBe(p.Principal, p.Nombre);
                PaletasTests.Contraste(p.Principal, superficie).ShouldBeGreaterThanOrEqualTo(3.0, p.Nombre);
            }
        }
        finally
        {
            ventana.Close();
            new AplicadorDeTema().Aplicar(Paleta.Petroleo);
        }
    });

    [Fact]
    public void ListaDeTarjetas_AgrupadaConMilesDeFilas_SoloDibujaLasQueSeVen() => aplicacion.Ejecutar(() =>
    {
        var vista = new ListCollectionView(Enumerable.Range(0, 3000).ToList());
        vista.GroupDescriptions.Add(new PropertyGroupDescription(null, new CadaCien()));
        var lista = new ListBox { Style = Estilo("ListaDeTarjetas"), ItemsSource = vista };
        lista.GroupStyle.Add(new GroupStyle());
        var ventana = new Window { Content = lista, Width = 400, Height = 600 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            VirtualizingPanel.GetScrollUnit(lista).ShouldBe(ScrollUnit.Pixel);
            VirtualizingPanel.GetVirtualizationMode(lista).ShouldBe(VirtualizationMode.Recycling);
            Descendientes<ListBoxItem>(lista).Count().ShouldBeInRange(1, 60);
        }
        finally
        {
            ventana.Close();
        }
    });

    [Fact]
    public void BarraDeAvance_LlenaLaParteQueLeToca() => aplicacion.Ejecutar(() =>
    {
        var barra = new ProgressBar { Style = Estilo("BarraDeAvance"), Value = 25, Width = 200 };
        var ventana = new Window { Content = new StackPanel { Children = { barra } }, Width = 300, Height = 100 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            barra.ActualHeight.ShouldBe(8);
            var avance = (FrameworkElement)barra.Template.FindName("PART_Indicator", barra);
            avance.ActualWidth.ShouldBe(50, 1);
        }
        finally
        {
            ventana.Close();
        }
    });

    private static Border Marca(ListBox lista, int indice)
    {
        var tarjeta = (ListBoxItem)lista.ItemContainerGenerator.ContainerFromIndex(indice);
        return (Border)tarjeta.Template.FindName("Marca", tarjeta);
    }

    private static Style Estilo(string clave) => (Style)System.Windows.Application.Current.FindResource(clave);

    private static Color Color(Brush brocha) => ((SolidColorBrush)brocha).Color;

    private static IEnumerable<T> Descendientes<T>(DependencyObject raiz) =>
        Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(raiz))
            .Select(i => VisualTreeHelper.GetChild(raiz, i))
            .SelectMany(h => h is T encontrado ? [encontrado] : Descendientes<T>(h));

    private sealed class CadaCien : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture) =>
            (int)value / 100;

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
