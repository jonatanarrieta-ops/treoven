using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Ledger.Desktop.Common;
using Ledger.Desktop.Tests.Dobles;

namespace Ledger.Desktop.Tests.Common;

[Collection(nameof(AplicacionDePrueba))]
public sealed class CursorEnCampoTests(AplicacionDePrueba aplicacion)
{
    // Con el ratón se elige dónde seguir escribiendo, aunque lo último del teclado haya sido Tab.
    [Fact]
    public void ConTabSeSeleccionaTodo_ConUnClicNo() => aplicacion.Ejecutar(() =>
    {
        var valor = new Wpf.Ui.Controls.TextBox { Text = "50000" };
        var motivo = new Wpf.Ui.Controls.TextBox { Text = "Aseo" };
        var campos = new StackPanel { Children = { valor, motivo } };
        CursorEnCampo.SeleccionarAlLlegarConTab(campos);
        var ventana = new Window { Content = campos, Width = 300, Height = 200 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            valor.Focus().ShouldBeTrue();
            Teclado.Presionar(Key.Tab);
            AplicacionDePrueba.Esperar();
            (motivo.IsKeyboardFocused, motivo.SelectedText).ShouldBe((true, "Aseo"));

            // Lo que hace WPF con un clic, sin el paso que pone el cursor donde está el ratón de verdad.
            valor.RaiseEvent(
                new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = Mouse.PreviewMouseDownEvent });
            valor.Focus().ShouldBeTrue();
            AplicacionDePrueba.Esperar();

            (valor.IsKeyboardFocused, valor.SelectedText).ShouldBe((true, string.Empty));
        }
        finally
        {
            ventana.Close();
        }
    });
}
