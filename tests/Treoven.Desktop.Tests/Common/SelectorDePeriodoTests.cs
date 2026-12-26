using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Treoven.Desktop.Common;
using Treoven.Desktop.Tests.Dobles;
using static Treoven.Desktop.Tests.Dobles.ArbolVisual;

namespace Treoven.Desktop.Tests.Common;

[Collection(nameof(AplicacionDePrueba))]
public sealed class SelectorDePeriodoTests(AplicacionDePrueba aplicacion)
{
    [Theory]
    [InlineData(Periodo.EsteMes, 900, "Periodo")]
    [InlineData(Periodo.Rango, 900, "Hasta")]
    [InlineData(Periodo.Rango, 500, "Hasta")]
    public void Selector_NoDejaEspacioPorFuera(Periodo periodo, double ancho, string ultimo) => ConElSelector(periodo, ancho, selector =>
    {
        Con(selector, "Periodo").TranslatePoint(default, selector).ShouldBe(default);
        var pieza = Con(selector, ultimo);
        var esquina = pieza.TranslatePoint(new Point(pieza.ActualWidth, pieza.ActualHeight), selector);

        esquina.X.ShouldBe(selector.ActualWidth, 0.5);
        esquina.Y.ShouldBe(selector.ActualHeight, 0.5);
    });

    [Theory]
    [InlineData(900, true)]
    [InlineData(500, false)]
    public void Fechas_AlLadoDeLaListaODebajo_ConSuEspacio(double ancho, bool alLado) => ConElSelector(Periodo.Rango, ancho, selector =>
    {
        var lista = Con(selector, "Periodo");
        var fechas = (FrameworkElement)Con(selector, "Desde").Parent;
        var donde = fechas.TranslatePoint(default, selector);

        donde.X.ShouldBe(alLado ? lista.ActualWidth + 12 : 0, 0.5);
        donde.Y.ShouldBe(alLado ? 0 : lista.ActualHeight + 8, 0.5);
    });

    [Theory]
    [InlineData("15/01/0202")]
    [InlineData("31/12/9999")]
    [InlineData("no es fecha")]
    public void FechaQueNoSeEntiende_VuelveLaAnteriorSeVeElAvisoYElLectorLoDice(string escrita) => ConElSelector(Periodo.Rango, 900, selector =>
    {
        var campo = (DatePicker)Con(selector, "Desde");
        var antes = campo.SelectedDate.ShouldNotBeNull();
        var texto = Descendientes<DatePickerTextBox>(campo).Single();
        texto.Focus().ShouldBeTrue();

        for (int vez = 0; vez < 2; vez++)
        {
            LectorDePantalla.LoQueAvisa(Window.GetWindow(selector), FechasEnTexto.NoEntendida, () =>
            {
                texto.Text = escrita;
                Teclado.Presionar(Key.Enter);
                AplicacionDePrueba.Esperar();
            }).ShouldContain(FechasEnTexto.NoEntendida);

            campo.SelectedDate.ShouldBe(antes);
            texto.Text.ShouldBe(antes.ToString("d", CultureInfo.CurrentCulture));
        }

        Descendientes<TextBlock>(selector).Single(t => t.Text == FechasEnTexto.NoEntendida).IsVisible.ShouldBeTrue();
    });

    private static Control Con(SelectorDePeriodo selector, string nombre) =>
        Descendientes<Control>(selector).Single(c => c is ComboBox or DatePicker && AutomationProperties.GetName(c) == nombre);

    private void ConElSelector(Periodo periodo, double ancho, Action<SelectorDePeriodo> prueba) => aplicacion.Ejecutar(() =>
    {
        var selector = new SelectorDePeriodo
        {
            DataContext = new PeriodoElegido(TimeProvider.System, Periodos.Opciones, periodo),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        var ventana = new Window { Content = new Border { Width = ancho, Child = selector }, Width = 960, Height = 300 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            prueba(selector);
        }
        finally
        {
            ventana.Close();
        }
    });
}
