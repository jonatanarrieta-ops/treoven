using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Ventas.Clientes;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;
using static Ledger.Desktop.Tests.Ventas.Clientes.DatosDeClientes;
using static Ledger.Desktop.Tests.Ventas.Clientes.PantallaDeClientes;

namespace Ledger.Desktop.Tests.Ventas.Clientes;

// Las compras del panel: solo se dibujan las que se ven, y con el teclado se recorren todas.
[Collection(nameof(AplicacionDePrueba))]
public sealed class HistorialDelClienteTests(AplicacionDePrueba aplicacion)
{
    private readonly HistorialFalso _historial = new();

    [Fact]
    public void HistorialLargo_SoloDibujaLasComprasQueSeVen_YLlegaHastaLaUltima()
    {
        ConHistorial(500, (marco, vm) =>
        {
            vm.Editor.Historial.Count.ShouldBe(500);
            Compras(marco).Count.ShouldBeInRange(1, 40);

            Campo(marco, "Nombre").Text = "Laura Restrepo";
            var panel = Deslizamiento(marco);
            panel.ScrollToEnd();
            AplicacionDePrueba.Esperar();

            Compras(marco).Count.ShouldBeInRange(1, 40);
            var ultima = Compras(marco).Single(b => Equals(b.DataContext, vm.Editor.Historial[^1]));
            ultima.TranslatePoint(new Point(0, ultima.ActualHeight), panel).Y.ShouldBeInRange(ultima.ActualHeight, panel.ActualHeight);

            // El formulario salió de la vista, pero sigue siendo el mismo y con lo que se escribió.
            panel.ScrollToTop();
            AplicacionDePrueba.Esperar();
            vm.Editor.Nombre.ShouldBe("Laura Restrepo");
            Campo(marco, "Nombre").Text.ShouldBe("Laura Restrepo");
        });
    }

    // Sin el formulario dibujado no habría a dónde volver con Mayús+Tab.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DeslizarHastaElFinal_NoSueltaElFormulario(bool escribiendo) => ConHistorial(500, (marco, _) =>
    {
        var nombre = Campo(marco, "Nombre");
        nombre.Focus();
        nombre.CaretIndex = 3;
        if (!escribiendo)
        {
            Boton(marco, "Guardar").Focus();
        }

        Deslizamiento(marco).ScrollToEnd();
        AplicacionDePrueba.Esperar();

        Descendientes<TextBox>(Panel(marco)).ShouldContain(nombre);
        nombre.CaretIndex.ShouldBe(3);
        nombre.IsKeyboardFocused.ShouldBe(escribiendo);
    });

    [Fact]
    public void ConTab_LasComprasSonUnaSolaParada() => ConHistorial(500, (marco, vm) =>
    {
        Campo(marco, "Contacto").Focus();

        Teclado.Presionar(Key.Tab);
        CompraConElFoco().ShouldBe(vm.Editor.Historial[0]);

        Teclado.Presionar(Key.Tab);
        Boton(marco, "Guardar").IsKeyboardFocused.ShouldBeTrue();

        Teclado.Presionar(Key.Tab, mayus: true);
        CompraConElFoco().ShouldBe(vm.Editor.Historial[0]);

        Teclado.Presionar(Key.Tab, mayus: true);
        Campo(marco, "Contacto").IsKeyboardFocused.ShouldBeTrue();
    });

    // Sin esperar entre teclas, como al dejar la flecha presionada.
    [Fact]
    public void ConLasFlechas_SeLlegaACualquierCompra_YSeVuelveDeUnaAlFormulario() => ConHistorial(120, (marco, vm) =>
    {
        var compras = vm.Editor.Historial;
        Compras(marco).ShouldNotContain(b => Equals(b.DataContext, compras[60]));
        Campo(marco, "Contacto").Focus();
        Teclado.Presionar(Key.Tab);

        Teclado.Presionar(Key.Up);
        CompraConElFoco().ShouldBe(compras[0]);

        for (int i = 1; i <= 60; i++)
        {
            Teclado.Presionar(Key.Down);
            CompraConElFoco().ShouldBe(compras[i]);
        }

        SeVeEntera(marco, (FrameworkElement)Keyboard.FocusedElement);

        for (int i = 0; i < 70; i++)
        {
            Teclado.Presionar(Key.Down);
        }

        CompraConElFoco().ShouldBe(compras[^1]);
        AplicacionDePrueba.Esperar();
        SeVeEntera(marco, (FrameworkElement)Keyboard.FocusedElement);

        // Al salir y volver se sigue en la misma compra.
        Teclado.Presionar(Key.Tab);
        Boton(marco, "Guardar").IsKeyboardFocused.ShouldBeTrue();
        Teclado.Presionar(Key.Tab, mayus: true);
        CompraConElFoco().ShouldBe(compras[^1]);

        Teclado.Presionar(Key.Tab, mayus: true);
        Campo(marco, "Contacto").IsKeyboardFocused.ShouldBeTrue();
        AplicacionDePrueba.Esperar();
        SeVeEntera(marco, Campo(marco, "Contacto"));
    });

    [Fact]
    public void SinCompras_TabPasaDelContactoAGuardar() => ConHistorial(0, (marco, _) =>
    {
        Campo(marco, "Contacto").Focus();

        Teclado.Presionar(Key.Tab);

        Boton(marco, "Guardar").IsKeyboardFocused.ShouldBeTrue();
    });

    [Fact]
    public void CompraAnulada_LlevaElMontoTachado()
    {
        _historial.Compras = _ =>
        [
            Compra(Guid.CreateVersion7(), 2, 85_000m) with { Anulada = true },
            Compra(Guid.CreateVersion7(), 1, 48_000m),
        ];

        ConElPanel((marco, _) =>
        {
            var textos = Compras(marco).SelectMany(Descendientes<TextBlock>).ToList();

            textos.Single(t => t.Text == "$ 85.000").TextDecorations.ShouldBe(TextDecorations.Strikethrough);
            textos.Single(t => t.Text == "$ 48.000").TextDecorations.ShouldBeEmpty();
        });
    }

    private static List<Button> Compras(Frame marco) =>
        [.. Botones(Panel(marco)).Where(b => b.DataContext is CompraDelCliente)];

    private static object? CompraConElFoco() => (Keyboard.FocusedElement as Button)?.DataContext;

    private static TextBox Campo(Frame marco, string nombre) =>
        Descendientes<TextBox>(Panel(marco)).Single(t => AutomationProperties.GetName(t) == nombre);

    private static Button Boton(Frame marco, string texto) => Botones(Panel(marco)).Single(b => Equals(b.Content, texto));

    private static ScrollViewer Deslizamiento(Frame marco) =>
        Descendientes<ScrollViewer>(Panel(marco)).Single(s => s.Name == "Desplazamiento");

    private static void SeVeEntera(Frame marco, FrameworkElement elemento)
    {
        var vista = Deslizamiento(marco);
        double arriba = elemento.TranslatePoint(default, vista).Y;
        arriba.ShouldBeGreaterThanOrEqualTo(-1);
        (arriba + elemento.ActualHeight).ShouldBeLessThanOrEqualTo(vista.ActualHeight + 1);
    }

    private void ConHistorial(int compras, Action<Frame, ClientesViewModel> prueba)
    {
        _historial.Compras = _ => [.. Enumerable.Range(1, compras).Select(i => Compra(Guid.CreateVersion7(), i))];
        ConElPanel(prueba);
    }

    private void ConElPanel(Action<Frame, ClientesViewModel> prueba) =>
        Abrir(aplicacion, new ClientesFalsos(), _historial, (marco, vm) =>
        {
            Tocar(Tarjetas(marco)[0]);
            prueba(marco, vm);
        }, 818, 660);
}
