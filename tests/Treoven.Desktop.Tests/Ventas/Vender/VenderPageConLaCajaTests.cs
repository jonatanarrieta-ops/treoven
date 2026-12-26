using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Treoven.Desktop.Caja;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Desktop.Ventas.Vender;
using Microsoft.Extensions.Logging.Abstractions;
using static Treoven.Desktop.Tests.Caja.CajaDePrueba;
using static Treoven.Desktop.Tests.Dobles.ArbolVisual;

namespace Treoven.Desktop.Tests.Ventas.Vender;

[Collection(nameof(AplicacionDePrueba))]
public sealed class VenderPageConLaCajaTests(AplicacionDePrueba aplicacion)
{
    private readonly VentasFalsas _ventas = new();
    private readonly VentanasDeCajaFalsas _ventanas = new();

    [Theory]
    [InlineData("precio")]
    [InlineData("boton")]
    [InlineData("fecha")]
    public void AlCancelar_ElFocoVuelveADondeEstaba(string desde) => ConLaPagina((marco, vm) =>
    {
        vm.Cobro.EsCredito = true;
        AplicacionDePrueba.Esperar();
        UIElement campo = desde switch
        {
            "precio" => Descendientes<TextBox>(marco).Single(t => t.DataContext is LineaEnVenta l && t.Text == l.TextoPrecio),
            "boton" => Descendientes<Button>(marco).Single(b => b.Name == "BotonCobrar"),
            _ => Descendientes<System.Windows.Controls.Primitives.DatePickerTextBox>(marco).Single(),
        };
        campo.Focus().ShouldBeTrue();
        var conElFoco = Keyboard.FocusedElement;
        Responder(Key.Escape);

        CobrarConF12();

        (_ventanas.Preguntas, _ventas.Llamadas).ShouldBe((1, 0));
        FocusManager.GetFocusedElement(Window.GetWindow(marco)).ShouldBeSameAs(conElFoco);
        Keyboard.FocusedElement.ShouldBeSameAs(conElFoco);
        vm.SinLineas.ShouldBeFalse();
    });

    [Fact]
    public void SiCobrarFalla_ElFocoVuelveALaFecha() => ConLaPagina((marco, vm) =>
    {
        vm.Cobro.EsCredito = true;
        AplicacionDePrueba.Esperar();
        Descendientes<System.Windows.Controls.Primitives.DatePickerTextBox>(marco).Single().Focus().ShouldBeTrue();
        var conElFoco = Keyboard.FocusedElement;
        var falla = new InvalidOperationException("base dañada");
        _ventanas.AlPreguntar = _ => Task.FromException<AntesDeCobrar>(falla);
        var errores = new List<Exception>();
        DispatcherUnhandledExceptionEventHandler anotar = (_, e) =>
        {
            errores.Add(e.Exception);
            e.Handled = true;
        };
        marco.Dispatcher.UnhandledException += anotar;
        try
        {
            CobrarConF12();
        }
        finally
        {
            marco.Dispatcher.UnhandledException -= anotar;
        }

        errores.ShouldBe([falla]);
        Keyboard.FocusedElement.ShouldBeSameAs(conElFoco);
    });

    [Fact]
    public void F12OtraVezConLaPreguntaAbierta_CobraUnaSolaVez() => ConLaPagina((marco, vm) =>
    {
        Responder(Key.F12, Key.F12, Key.Enter);

        CobrarConF12();

        (_ventanas.Preguntas, _ventas.Llamadas).ShouldBe((1, 1));
        vm.SinLineas.ShouldBeTrue();
        Descendientes<TextBox>(marco).Single(t => t.Name == "Buscador").IsFocused.ShouldBeTrue();
    });

    // La primera espera termina con la ventana todavía abierta; la segunda, cuando ya se siguió con su respuesta.
    private static void CobrarConF12()
    {
        Teclado.Presionar(Key.F12);
        AplicacionDePrueba.Esperar();
        AplicacionDePrueba.Esperar();
    }

    // Cede el hilo como el programa mientras lee la caja.
    private void Responder(params Key[] teclas) => _ventanas.AlPreguntar = async sePuedeVender =>
    {
        await Dispatcher.Yield(DispatcherPriority.Background);
        var pregunta = new AbrirAntesDeCobrarViewModel(
            new CajaFalsa { Estado = SinAbrir() }, NullLogger<AbrirAntesDeCobrarViewModel>.Instance);
        return await pregunta.PreguntarAsync(sePuedeVender, () =>
        {
            var ventana = new VentanaAbrirAntesDeCobrar(pregunta);
            AplicacionDePrueba.SacarDeLaPantalla(ventana);
            ventana.Dispatcher.InvokeAsync(
                () =>
                {
                    try
                    {
                        foreach (var tecla in teclas)
                        {
                            Teclado.Presionar(tecla);
                        }
                    }
                    finally
                    {
                        ventana.Close();
                    }
                },
                DispatcherPriority.ApplicationIdle);
            ventana.ShowDialog();
        });
    };

    private void ConLaPagina(Action<Frame, VenderViewModel> prueba) => PantallaDeVender.Abrir(
        aplicacion,
        _ventas,
        new ProductosFalsos(),
        (marco, vm) =>
        {
            vm.AgregarCommand.Execute(vm.Productos[0]);
            AplicacionDePrueba.Esperar();
            prueba(marco, vm);
        },
        _ventanas);
}
