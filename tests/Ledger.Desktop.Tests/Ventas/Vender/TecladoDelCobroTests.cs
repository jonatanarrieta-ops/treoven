using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Ventas.Vender;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;

namespace Ledger.Desktop.Tests.Ventas.Vender;

// Lo que el cobro comparte con otras pantallas: la pista de dos opciones y el campo con lista desplegable.
[Collection(nameof(AplicacionDePrueba))]
public sealed class TecladoDelCobroTests(AplicacionDePrueba aplicacion)
{
    [Fact]
    public void Flechas_CambianEntreDeContadoYACredito_YConservanLoEscrito() => ConLaPagina((marco, vm) =>
    {
        (vm.Cobro.Cliente, vm.Cobro.Abono) = ("Marta Gómez", "5.000");
        Opcion(marco, "De contado").Focus().ShouldBeTrue();

        Presionar(Key.Right);
        (Opcion(marco, "A crédito").IsKeyboardFocused, vm.Cobro.EsCredito).ShouldBe((true, true));
        Presionar(Key.Left);
        (Opcion(marco, "De contado").IsKeyboardFocused, vm.Cobro.EsCredito).ShouldBe((true, false));
        Presionar(Key.Right);

        Cliente(marco).Text.ShouldBe("Marta Gómez");
        (vm.Cobro.Cliente, vm.Cobro.Abono).ShouldBe(("Marta Gómez", "5.000"));
    });

    [Fact]
    public void AlLlegarAlCliente_ElCampoDiceSuNombre() => ConLaPagina((marco, _) =>
    {
        Cliente(marco).Focus();

        LectorDePantalla.NombreDelEnfocado().ShouldBe("Cliente");
    });

    private static ComboBox Cliente(DependencyObject raiz) => Descendientes<ComboBox>(raiz).Single(c => c.IsEditable);

    private static RadioButton Opcion(DependencyObject raiz, string texto) =>
        Descendientes<RadioButton>(raiz).Single(r => Equals(r.Content, texto));

    private static void Presionar(Key tecla)
    {
        Teclado.Presionar(tecla);
        AplicacionDePrueba.Esperar();
    }

    private void ConLaPagina(Action<Frame, VenderViewModel> prueba) =>
        PantallaDeVender.Abrir(aplicacion, new VentasFalsas(), new ProductosFalsos(), prueba);
}
