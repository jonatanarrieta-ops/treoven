using System.Globalization;
using System.Windows.Input;
using Ivranoq.Desktop.Tests.Dobles;
using Ivranoq.Desktop.Ventas.Vender;
using Wpf.Ui.Controls;
using static Ivranoq.Desktop.Tests.Dobles.ArbolVisual;
using TextBox = System.Windows.Controls.TextBox;

namespace Ivranoq.Desktop.Tests.Ventas.Vender;

[Collection(nameof(AplicacionDePrueba))]
public sealed class VenderMientrasSeGuardaTests(AplicacionDePrueba aplicacion)
{
    private const string Espere = "Espere a que se guarde la venta.";

    private readonly VentasFalsas _ventas = new();
    private readonly TaskCompletionSource _guardado = new();

    [Theory]
    [InlineData("tarjeta")]
    [InlineData("enter")]
    [InlineData("sumar")]
    [InlineData("restar")]
    [InlineData("cantidad")]
    [InlineData("precio")]
    [InlineData("quitar")]
    [InlineData("vaciar")]
    public async Task CambiarLaVenta_NoHaceNadaYLoDice(string como)
    {
        var (vm, cobro) = await GuardandoAsync();
        var linea = vm.Carrito.Lineas.Single();

        Cambiar(vm, linea, como);

        (vm.Aviso.EstaVisible, vm.Aviso.Mensaje, vm.Aviso.Severidad).ShouldBe((true, Espere, InfoBarSeverity.Warning));
        vm.Carrito.Lineas.ShouldHaveSingleItem().ShouldBeSameAs(linea);
        (linea.TextoCantidad, linea.TextoPrecio, vm.Carrito.Total).ShouldBe(("2", "48.000", 96_000m));

        _guardado.SetResult();
        await cobro;
        (vm.HayCobrada, vm.SinLineas, vm.Aviso.EstaVisible).ShouldBe((true, true, false));
    }

    [Fact]
    public async Task SiLaVentaNoSeGuardo_SePuedeVolverACambiarYQuedaElMotivo()
    {
        _ventas.Error = "No hay suficiente stock.";
        var (vm, cobro) = await GuardandoAsync();
        var linea = vm.Carrito.Lineas.Single();
        vm.Carrito.SumarCommand.Execute(linea);
        _guardado.SetResult();
        await cobro;

        vm.Aviso.Mensaje.ShouldBe("No hay suficiente stock.");
        linea.TextoPrecio = "40.000";
        vm.Carrito.SumarCommand.Execute(linea);

        (linea.TextoCantidad, linea.TextoPrecio).ShouldBe(("3", "40.000"));
    }

    [Fact]
    public async Task LoEscritoSinEnter_SeConserva()
    {
        var (vm, cobro) = await GuardandoAsync();

        vm.Texto = "TER-01";
        _guardado.SetResult();
        await cobro;

        (vm.HayCobrada, vm.Texto).ShouldBe((true, "TER-01"));
        vm.Productos.ShouldHaveSingleItem().Producto.Id.ShouldBe(ProductosFalsos.Termo);
    }

    [Fact]
    public void LeerOtroCodigo_NoBorraElPrimero() =>
        PantallaDeVender.Abrir(aplicacion, _ventas, new ProductosFalsos(), (marco, vm) =>
        {
            vm.AgregarCommand.Execute(vm.Productos[0]);
            _ventas.Registro = _guardado.Task;
            Teclado.Presionar(Key.F12);

            Leer("TER-01");
            Leer("LIB-01");

            vm.Texto.ShouldBe("TER-01");
            vm.Aviso.Mensaje.ShouldBe(Espere);
            _guardado.SetResult();
            AplicacionDePrueba.Esperar();
            Descendientes<TextBox>(marco).Single(t => t.Name == "Buscador").SelectedText.ShouldBe("TER-01");

            Teclado.Presionar(Key.Enter);
            AplicacionDePrueba.Esperar();
            vm.Carrito.Lineas.ShouldHaveSingleItem().Producto.Producto.Id.ShouldBe(ProductosFalsos.Termo);
            vm.Texto.ShouldBeEmpty();
        });

    [Theory]
    [InlineData(null)]
    [InlineData("No hay suficiente stock.")]
    public void LeerOtroCodigoCuandoYaSeGuardo_NoLoPegaAlQueEsperaba(string? error) =>
        PantallaDeVender.Abrir(aplicacion, _ventas, new ProductosFalsos(), (_, vm) =>
        {
            _ventas.Error = error;
            vm.AgregarCommand.Execute(vm.Productos[0]);
            _ventas.Registro = _guardado.Task;
            Teclado.Presionar(Key.F12);
            Leer("TER-01");
            _guardado.SetResult();
            AplicacionDePrueba.Esperar();

            Escribir("NO-ESTA");

            vm.Texto.ShouldBe("NO-ESTA");
        });

    [Fact]
    public void EnterSinHaberEscrito_NoPierdeElCodigoQueSigue() =>
        PantallaDeVender.Abrir(aplicacion, _ventas, new ProductosFalsos(), (_, vm) =>
        {
            vm.AgregarCommand.Execute(vm.Productos[0]);
            _ventas.Registro = _guardado.Task;
            Teclado.Presionar(Key.F12);
            Leer(string.Empty);

            Leer("TER-01");

            vm.Texto.ShouldBe("TER-01");
            _guardado.SetResult();
            AplicacionDePrueba.Esperar();
        });

    private static void Leer(string codigo)
    {
        Escribir(codigo);
        Teclado.Presionar(Key.Enter);
        AplicacionDePrueba.Esperar();
    }

    private static void Escribir(string codigo)
    {
        foreach (char letra in codigo)
        {
            TextCompositionManager.StartComposition(
                new TextComposition(InputManager.Current, Keyboard.FocusedElement, letra.ToString()));
        }
    }

    private static void Cambiar(VenderViewModel vm, LineaEnVenta linea, string como)
    {
        switch (como)
        {
            case "tarjeta":
                vm.AgregarCommand.Execute(vm.Productos[1]);
                break;
            case "enter":
                vm.Texto = "TER-01";
                vm.AgregarBuscadoCommand.Execute(null);
                break;
            case "sumar":
                vm.Carrito.SumarCommand.Execute(linea);
                break;
            case "restar":
                vm.Carrito.RestarCommand.Execute(linea);
                break;
            case "cantidad":
                linea.TextoCantidad = "3";
                break;
            case "precio":
                linea.TextoPrecio = "1.000";
                break;
            case "quitar":
                vm.Carrito.QuitarCommand.Execute(linea);
                break;
            default:
                vm.VaciarCommand.Execute(null);
                break;
        }
    }

    private async Task<(VenderViewModel Vm, Task Cobro)> GuardandoAsync()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var vm = new VenderViewModel(
            _ventas, new ProductosFalsos(), new ImagenesFalsas(), new VentanasDeCajaFalsas(),
            new RecibosFalsos().ViewModel(), new RegistroFalso<VenderViewModel>());
        await vm.CargarAsync();
        vm.AgregarCommand.Execute(vm.Productos[0]);
        vm.AgregarCommand.Execute(vm.Productos[0]);
        _ventas.Registro = _guardado.Task;
        return (vm, vm.CobrarCommand.ExecuteAsync(null));
    }
}
