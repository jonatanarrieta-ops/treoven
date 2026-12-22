using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using Ledger.Desktop.Tests.Dobles;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;
using static Ledger.Desktop.Tests.Gastos.PantallaDeGastos;

namespace Ledger.Desktop.Tests.Gastos;

// Lo que el formulario comparte con otras pantallas: la pista de dos opciones y los campos con lista desplegable.
[Collection(nameof(AplicacionDePrueba))]
public sealed class TecladoDelFormularioTests(AplicacionDePrueba aplicacion)
{
    [Theory]
    [InlineData("Concepto", "Concepto")]
    [InlineData("Proveedor", "Proveedor (opcional)")]
    public void ElCampoConLista_DiceSuNombre(string campo, string nombre) => ConLaPagina((marco, _) =>
    {
        Con<ComboBox>(marco, campo).Focus();

        UIElementAutomationPeer.CreatePeerForElement((UIElement)Keyboard.FocusedElement).GetName().ShouldBe(nombre);
    });

    [Fact]
    public void Tab_EntraPorElTipoElegido_YLasFlechasLoCambian() => ConLaPagina((marco, gastos) =>
    {
        var formulario = gastos.ViewModel.Formulario;
        formulario.EsFijo.ShouldBeFalse();
        Con<ComboBox>(marco, "Concepto").Focus();

        Teclado.Presionar(Key.Tab, mayus: true);
        Opcion(marco, "Variable").IsKeyboardFocused.ShouldBeTrue();
        Presionar(Key.Left);

        (Opcion(marco, "Fijo").IsKeyboardFocused, formulario.EsFijo).ShouldBe((true, true));
        Presionar(Key.Tab);
        Con<ComboBox>(marco, "Concepto").IsKeyboardFocusWithin.ShouldBeTrue();
    });

    private static RadioButton Opcion(DependencyObject raiz, string texto) =>
        Descendientes<RadioButton>(raiz).Single(r => Equals(r.Content, texto));

    private void ConLaPagina(Action<Frame, GastosDePrueba> prueba) => Abrir(aplicacion, prueba, 1018, 662, preparar: null);
}
