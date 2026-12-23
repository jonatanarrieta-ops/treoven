using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Ledger.Desktop.Tests.Dobles;

// Lo que otro programa le hace al foco de una ventana de prueba, y lo que sí le puede hacer otra ventana de la misma prueba.
[Collection(nameof(AplicacionDePrueba))]
public sealed class FocoDeLasVentanasTests(AplicacionDePrueba aplicacion)
{
    private const int PierdeElFoco = 0x0008;

    // Windows casi nunca dice qué ventana lo recibe; si lo dice, no es de las pruebas.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void OtroProgramaPasaAlFrente_ElFocoSigueEnElCampo(int quienLoRecibe) => ConDosCampos((ventana, primero, segundo) =>
    {
        primero.Focus().ShouldBeTrue();

        PasarOtroProgramaAlFrente(ventana, quienLoRecibe);

        Keyboard.FocusedElement.ShouldBeSameAs(primero);
        AplicacionDePrueba.Esperar();
        Teclado.Presionar(Key.Tab);
        Keyboard.FocusedElement.ShouldBeSameAs(segundo);
    });

    [Fact]
    public void OtroProgramaPasaAlFrente_ConUnaVentanaModal_ElFocoSigueEnElla() => ConDosCampos((ventana, primero, _) =>
    {
        primero.Focus().ShouldBeTrue();
        IInputElement? conElFoco = null;

        var campo = ConUnaModal((modal, _) =>
        {
            PasarOtroProgramaAlFrente(modal);
            AplicacionDePrueba.Esperar();
            conElFoco = Keyboard.FocusedElement;
        });

        conElFoco.ShouldBeSameAs(campo);
        Keyboard.FocusedElement.ShouldBeSameAs(primero);
    });

    [Fact]
    public void OtraVentanaDeLaPrueba_SiSeLlevaElFoco_YAlCerrarseLoDevuelve() => ConDosCampos((_, primero, _) =>
    {
        primero.Focus().ShouldBeTrue();
        int perdidas = 0;
        primero.LostKeyboardFocus += (_, _) => perdidas++;

        ConUnaModal((_, campo) =>
        {
            Keyboard.FocusedElement.ShouldBeSameAs(campo);
            (primero.IsKeyboardFocused, perdidas).ShouldBe((false, 1));
        });

        Keyboard.FocusedElement.ShouldBeSameAs(primero);
    });

    // Si dejara de notarlo, las pruebas que usan ConOtraVentanaEncima pasarían siempre.
    [Fact]
    public void ConOtraVentanaEncima_NotaQueLaPaginaIntentaQuitarleElFoco() => ConDosCampos((_, primero, segundo) =>
        Should.Throw<ShouldAssertException>(() => AplicacionDePrueba.ConOtraVentanaEncima(primero, () => segundo.Focus()))
            .Message.ShouldContain("intentó quitarle el foco"));

    // Lo mismo que manda Windows.
    private static void PasarOtroProgramaAlFrente(Window ventana, int quienLoRecibe = 0) =>
        SendMessage(((HwndSource)PresentationSource.FromVisual(ventana)).Handle, PierdeElFoco, quienLoRecibe, 0);

    private static TextBox ConUnaModal(Action<Window, TextBox> mientras)
    {
        var campo = new TextBox();
        var modal = new Window { Style = null, Content = campo };
        AplicacionDePrueba.SacarDeLaPantalla(modal);
        Exception? error = null;
        modal.Dispatcher.InvokeAsync(
            () =>
            {
                error = Record.Exception(() =>
                {
                    campo.Focus().ShouldBeTrue();
                    mientras(modal, campo);
                });
                modal.Close();
            },
            DispatcherPriority.ApplicationIdle);
        modal.ShowDialog();
        error.ShouldBeNull();
        return campo;
    }

    private void ConDosCampos(Action<Window, TextBox, TextBox> prueba) => aplicacion.Ejecutar(() =>
    {
        TextBox primero = new(), segundo = new();
        var ventana = new Window { Style = null, Content = new StackPanel { Children = { primero, segundo } }, Width = 300, Height = 200 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            prueba(ventana, primero, segundo);
        }
        finally
        {
            ventana.Close();
        }
    });

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint SendMessage(nint ventana, int mensaje, nint quienLoRecibe, nint dato);
}
