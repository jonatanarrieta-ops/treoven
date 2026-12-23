using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Ledger.Desktop.Tests.Dobles;
using static Ledger.Desktop.Tests.Compras.VentanaDeCompraAbierta;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;

namespace Ledger.Desktop.Tests.Compras;

// Dónde queda el cursor: lo que está a medio escribir no se pierde, y un error lleva a lo que hay que corregir.
[Collection(nameof(AplicacionDePrueba))]
public sealed class VentanaNuevaCompraFocoTests(AplicacionDePrueba aplicacion)
{
    // Se va a mirar la factura y se vuelve: lo siguiente que se escriba continúa, no reemplaza.
    [Fact]
    public void VolverDeOtraVentana_DejaElCursorDondeIba() => Abrir(aplicacion, abierta =>
    {
        var costo = CostoAMedias(abierta);

        AplicacionDePrueba.ConOtraVentanaEncima(costo, () => costo.IsKeyboardFocused.ShouldBeFalse());

        SigueAMedias(costo);
    });

    [Fact]
    public void CerrarElMenuDelCampo_DejaElCursorDondeIba() => Abrir(aplicacion, abierta =>
    {
        var costo = CostoAMedias(abierta);

        Teclado.Soltar(Key.Apps);
        AplicacionDePrueba.Esperar();
        costo.IsKeyboardFocused.ShouldBeFalse("El menú no se abrió.");
        Presionar(Key.Escape);

        SigueAMedias(costo);
    });

    // Lo que se cambiara mientras tanto se vería, pero no se guardaría.
    [Fact]
    public void MientrasSeGuarda_NoSePuedeCambiarNada() => Abrir(aplicacion, abierta =>
    {
        var registro = new TaskCompletionSource();
        (abierta.Servicio.Registro, abierta.Servicio.Error) = (registro.Task, "Uno de los productos de la compra ya no existe.");
        abierta.Agregar("libreta");
        Control[] controles =
        [
            abierta.Buscador, abierta.Campo(0, "Cantidad"), abierta.Campo(0, "Costo"), abierta.Con<ComboBox>("Proveedor"),
            abierta.Con<DatePicker>("Fecha"), abierta.Con<TextBox>("Cargos"), abierta.Con<Button>("Guardar"),
            abierta.Con<Button>("Cancelar"),
        ];
        Guardar(abierta);

        controles.ShouldAllBe(c => !c.IsEnabled);

        registro.SetResult();
        AplicacionDePrueba.Esperar();

        // No se guardó: todo vuelve a servir, y se puede reintentar o salir con Esc.
        controles.ShouldAllBe(c => c.IsEnabled);
        abierta.Con<Button>("Guardar").IsKeyboardFocused.ShouldBeTrue();
        Presionar(Key.Escape);
        abierta.Dialogos.Preguntas.ShouldBe(1);
    });

    [Theory]
    [InlineData("Proveedor", "Escriba el nombre del proveedor.")]
    [InlineData("Fecha", "Elija la fecha de la compra.")]
    [InlineData("Cargos", "Escriba los cargos como un valor, por ejemplo 12.000, o déjelos vacíos.")]
    public void Guardar_ConUnDatoMalo_LlevaElCursorAEl(string campo, string mensaje) => Abrir(aplicacion, abierta =>
    {
        abierta.Agregar("libreta");
        abierta.Vm.Proveedor = campo == "Proveedor" ? "" : "Temu";
        abierta.Vm.Fecha = campo == "Fecha" ? null : DateTime.Today;
        abierta.Vm.Cargos = campo == "Cargos" ? "12abc" : "";

        Guardar(abierta);

        abierta.Vm.Aviso.Mensaje.ShouldBe(mensaje);
        abierta.Con<Control>(campo).IsKeyboardFocusWithin.ShouldBeTrue();
        Keyboard.FocusedElement.ShouldBeAssignableTo<TextBox>()!.SelectedText.ShouldBe(abierta.Vm.Cargos);
    });

    [Fact]
    public void AlLlegarAlProveedor_ElCampoDiceSuNombre() => Abrir(aplicacion, abierta =>
    {
        abierta.Con<ComboBox>("Proveedor").Focus();

        LectorDePantalla.NombreDelEnfocado().ShouldBe("Proveedor");
    });

    // Sin productos no hay línea a la que ir: se va a buscarlos.
    [Fact]
    public void Guardar_SinProductos_LlevaElCursorAlBuscador() => Abrir(aplicacion, abierta =>
    {
        abierta.Servicio.Error = "Agregue al menos un producto a la compra.";

        Guardar(abierta);

        abierta.Buscador.IsKeyboardFocused.ShouldBeTrue();
    });

    private static void Guardar(VentanaDeCompraAbierta abierta)
    {
        abierta.Con<Button>("Guardar").Focus().ShouldBeTrue();
        Presionar(Key.Enter);
    }

    private static TextBox CostoAMedias(VentanaDeCompraAbierta abierta)
    {
        abierta.Agregar("libreta");
        Presionar(Key.Tab);
        var costo = abierta.Campo(0, "Costo");
        costo.IsKeyboardFocused.ShouldBeTrue();
        costo.Text = "52";
        costo.CaretIndex = 2;
        return costo;
    }

    private static void SigueAMedias(TextBox costo)
    {
        costo.IsKeyboardFocused.ShouldBeTrue();
        (costo.Text, costo.SelectionLength, costo.CaretIndex).ShouldBe(("52", 0, 2));
    }
}
