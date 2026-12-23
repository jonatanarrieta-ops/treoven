using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Ledger.Desktop.Ajustes;
using Ledger.Desktop.Tests.Dobles;
using ToggleSwitch = Wpf.Ui.Controls.ToggleSwitch;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;

namespace Ledger.Desktop.Tests.Ajustes;

[Collection(nameof(AplicacionDePrueba))]
public sealed class SeccionListasTests(AplicacionDePrueba aplicacion)
{
    // La lista se vuelve a leer: sin esto, para marcar la siguiente habría que recorrer toda la ventana otra vez.
    [Fact]
    public void MarcarConElTeclado_DejaElFocoEnLaMismaCasilla() => ConLaSeccion(1000, (ventana, vm, servicio) =>
    {
        var id = vm.Elementos[1].Id;
        var antes = CasillaDe(ventana, id);
        antes.Focus();

        Teclado.Presionar(Key.Space);
        Teclado.Soltar(Key.Space);
        AplicacionDePrueba.Esperar();

        servicio.MarcasCambiadas.ShouldBe([(vm.Tipo, id, true)]);
        var despues = CasillaDe(ventana, id);
        despues.ShouldNotBeSameAs(antes);
        despues.IsKeyboardFocused.ShouldBeTrue();
    });

    [Theory]
    [InlineData(null)]
    [InlineData("Debe quedar al menos un método de pago activo.")]
    public void CambiarActivoConElTeclado_DejaElFocoEnElMismoInterruptor(string? error) => ConLaSeccion(1000, (ventana, vm, servicio) =>
    {
        servicio.ErrorAlCambiarActivo = error;
        var id = vm.Elementos[1].Id;
        var antes = InterruptorDe(ventana, id);
        antes.Focus();

        Teclado.Presionar(Key.Space);
        Teclado.Soltar(Key.Space);
        AplicacionDePrueba.Esperar();

        servicio.Lecturas.ShouldBe(2);
        var despues = InterruptorDe(ventana, id);
        despues.ShouldNotBeSameAs(antes);
        despues.IsKeyboardFocused.ShouldBeTrue();
    });

    [Fact]
    public void Categorias_NoDibujanNingunaCasilla() => ConLaSeccion(1000, (ventana, vm, _) =>
    {
        Descendientes<CheckBox>(ventana).Count(c => c.IsVisible).ShouldBe(3);

        vm.EsCategorias = true;
        AplicacionDePrueba.Esperar();

        Descendientes<CheckBox>(ventana).Count(c => c.IsVisible).ShouldBe(0);
    });

    [Fact]
    public void NombreQueNoCabe_TerminaEnPuntosSuspensivos() => ConLaSeccion(520, (ventana, _, _) =>
    {
        var nombre = Descendientes<TextBlock>(ventana).Single(t => t.Name == "Nombre" && t.Text == "Transferencia");

        nombre.TextTrimming.ShouldBe(TextTrimming.CharacterEllipsis);
        var entero = new TextBlock
        {
            Text = nombre.Text, FontFamily = nombre.FontFamily, FontSize = nombre.FontSize, FontWeight = nombre.FontWeight,
        };
        entero.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        entero.DesiredSize.Width.ShouldBeGreaterThan(nombre.ActualWidth);
        double fin = nombre.TranslatePoint(new Point(nombre.ActualWidth, 0), ventana).X;
        var casilla = Descendientes<CheckBox>(ventana).Single(c => c.DataContext == nombre.DataContext);
        fin.ShouldBeLessThanOrEqualTo(casilla.TranslatePoint(default, ventana).X);
    });

    private static CheckBox CasillaDe(Window ventana, Guid id) =>
        Descendientes<CheckBox>(ventana).Single(c => c.DataContext is FilaDeLista fila && fila.Id == id);

    private static ToggleSwitch InterruptorDe(Window ventana, Guid id) =>
        Descendientes<ToggleSwitch>(ventana).Single(c => c.DataContext is FilaDeLista fila && fila.Id == id);

    private void ConLaSeccion(double ancho, Action<Window, ListasViewModel, ListasFalsas> prueba) => aplicacion.Ejecutar(() =>
    {
        var servicio = new ListasFalsas();
        var vm = new ListasViewModel(servicio, new DialogosFalsos());
        var ventana = new Window { Content = new SeccionListas { DataContext = vm }, Width = ancho, Height = 800 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            vm.CargarAsync().IsCompletedSuccessfully.ShouldBeTrue();
            AplicacionDePrueba.Esperar();
            prueba(ventana, vm, servicio);
        }
        finally
        {
            ventana.Close();
        }
    });
}
