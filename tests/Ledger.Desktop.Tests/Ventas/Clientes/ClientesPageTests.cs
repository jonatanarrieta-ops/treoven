using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Ledger.Desktop.Common;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Ventas.Clientes;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;
using static Ledger.Desktop.Tests.Ventas.Clientes.DatosDeClientes;
using static Ledger.Desktop.Tests.Ventas.Clientes.PantallaDeClientes;

namespace Ledger.Desktop.Tests.Ventas.Clientes;

[Collection(nameof(AplicacionDePrueba))]
public sealed class ClientesPageTests(AplicacionDePrueba aplicacion)
{
    private static readonly string[] Acciones = ["Guardar", "Eliminar"];

    private readonly ClientesFalsos _clientes = new();
    private readonly HistorialFalso _historial = new();

    [Fact]
    public void ConDosMilClientes_SoloDibujaLosQueSeVenYTodosDelMismoTamano()
    {
        _clientes.Llenar(2000);

        ConLaPagina((marco, vm) =>
        {
            var tarjetas = Tarjetas(marco);

            vm.Clientes.Count.ShouldBe(2000);
            tarjetas.Count.ShouldBeInRange(6, 40);
            tarjetas.Select(t => (Math.Round(t.ActualWidth), t.ActualHeight)).Distinct().ShouldHaveSingleItem().ActualHeight.ShouldBe(138);
        });
    }

    // 528: dos tarjetas en el tamaño mínimo, 250 cada una con su separación. 818 y 1018: lo que le queda a la página en
    // ventanas de 900 y 1100.
    [Theory]
    [InlineData(528, false)]
    [InlineData(818, false)]
    [InlineData(818, true)]
    [InlineData(1018, true)]
    public void UnaDeudaEnorme_SeVeCompletaYNadaSeSaleDeLaTarjeta(double ancho, bool conPanel)
    {
        _clientes.Todos[0] = Cliente(Laura, "Luisa Fernanda Pérez Castañeda de la Hoz", Deuda(125_250_000m, 126_000_000m, 1234), 1234);
        _clientes.Todos[1] = _clientes.Todos[0] with
        {
            Id = Carolina,
            Deuda = Deuda(125_250_000m, 250_000_000m) with { FechaAcordada = new DateOnly(2025, 12, 28) },
        };
        _historial.Compras = _ => [Compra(VentaDeLaura, 1234, 125_250_000m)];

        ConLaPagina((marco, vm) =>
        {
            if (conPanel)
            {
                Tocar(Tarjetas(marco)[0]);
            }

            Tarjetas(marco).Count.ShouldBe(2);
            foreach (var tarjeta in Tarjetas(marco))
            {
                NadaSeSale(tarjeta);
                SeVeCompleto(tarjeta, "$ 125.250.000");
            }

            SeVeCompleto(marco, "$ 250.500.000");
            if (conPanel)
            {
                Panel(marco).ActualWidth.ShouldBe(340);
                NadaSeSale(Panel(marco));
                Textos(Panel(marco)).Where(t => t.Text == "$ 125.250.000").Count().ShouldBe(2);
                SeVeCompleto(Panel(marco), "$ 125.250.000");
                SeVeCompleto(Panel(marco), "N° 1234 · 2 dic.");
            }
        }, ancho);
    }

    [Fact]
    public void TocarUnaTarjeta_AbreElPanel_YAlCerrarloVuelveTodoElAncho() => ConLaPagina((marco, vm) =>
    {
        Panel(marco).IsVisible.ShouldBeFalse();
        double completa = ListaDe(marco).ActualWidth;

        Tocar(Tarjetas(marco)[0]);

        Panel(marco).IsVisible.ShouldBeTrue();
        ListaDe(marco).ActualWidth.ShouldBeLessThan(completa - 340);
        Tarjetas(marco).Select(AutomationProperties.GetItemStatus).ShouldBe(["Elegido", ""]);

        var cerrar = Botones(Panel(marco)).Single(b => AutomationProperties.GetName(b) == "Cerrar");
        cerrar.Focus();
        Tocar(cerrar);

        Panel(marco).IsVisible.ShouldBeFalse();
        ListaDe(marco).ActualWidth.ShouldBe(completa);
        Tarjetas(marco).Select(AutomationProperties.GetItemStatus).ShouldAllBe(e => e.Length == 0);
        Keyboard.FocusedElement.ShouldBe(Tarjetas(marco)[0]);
    });

    // En Carbón, el borde solo se confunde con el que sale al pasar el ratón.
    [Fact]
    public void TarjetaElegida_LlevaUnaFranja_YSuContenidoNoSeMueve() => ConLaPagina((marco, _) =>
    {
        Tocar(Tarjetas(marco)[0]);

        var (elegida, otra) = (Tarjetas(marco)[0], Tarjetas(marco)[1]);
        elegida.BorderThickness.Left.ShouldBeGreaterThanOrEqualTo(elegida.BorderThickness.Right + 3);
        ((SolidColorBrush)elegida.BorderBrush).Color
            .ShouldBe(((SolidColorBrush)System.Windows.Application.Current.FindResource("BrochaMarca")).Color);
        (elegida.BorderThickness.Left + elegida.Padding.Left).ShouldBe(otra.BorderThickness.Left + otra.Padding.Left);
        (elegida.BorderThickness.Top + elegida.Padding.Top).ShouldBe(otra.BorderThickness.Top + otra.Padding.Top);
    });

    [Fact]
    public void ALaPersonaSeLeHablaDeUsted() => ConLaPagina((marco, _) =>
        Textos(marco).Select(t => t.Text).ShouldContain("Le deben"));

    [Fact]
    public void DespuesDeGuardar_LosLectoresDePantallaVenLasTarjetasYLasCompras() => ConLaPagina((marco, vm) =>
    {
        var ventana = Window.GetWindow(marco);
        LectorDePantalla.Leer(ventana, "Tarjetas").ShouldNotBeEmpty();
        Tocar(Tarjetas(marco)[1]);
        LectorDePantalla.Leer(ventana, "Panel").ShouldNotBeEmpty();
        vm.Editor.Contacto = "311";

        vm.Editor.GuardarCommand.Execute(null);
        AplicacionDePrueba.Esperar();

        var tarjetas = LectorDePantalla.Leer(ventana, "Tarjetas");
        tarjetas.Where(e => e.EsBoton && e.SeVe).Select(e => e.Nombre).ShouldBe(vm.Clientes.Select(c => c.Lectura));
        var panel = LectorDePantalla.Leer(ventana, "Panel");
        panel.Where(e => e.EsBoton && e.SeVe).Select(e => e.Nombre)
            .ShouldBe(["Cerrar", vm.Editor.Historial[0].Lectura, "Guardar", "Eliminar"], ignoreOrder: true);
        tarjetas.Concat(panel).ShouldAllBe(e => !e.Nombre.Contains('{'));
    });

    [Fact]
    public void Filtros_ElegirUno_DejaSoloEseMarcado_YSalirNoVuelveABuscar() => ConLaPagina((marco, vm) =>
    {
        Descendientes<RadioButton>(marco).Single(r => Equals(r.Content, "Deben")).IsChecked = true;
        AplicacionDePrueba.Esperar();

        Descendientes<RadioButton>(marco).Where(r => r.IsChecked == true).Select(r => r.Content).ShouldBe(["Deben"]);
        Tarjetas(marco).Count.ShouldBe(1);
        int busquedas = _clientes.Busquedas;

        marco.Navigate(new Page());
        AplicacionDePrueba.Esperar();

        vm.SoloQueDeben.ShouldBeTrue();
        _clientes.Busquedas.ShouldBe(busquedas);
    });

    [Fact]
    public void F2_LlevaAlBuscador_YSoloMientrasLaPaginaEstaAbierta() => ConLaPagina((marco, _) =>
    {
        Presionar(marco, Key.F2).ShouldBeTrue();
        Descendientes<TextBox>(marco).Single(t => t.Name == "Buscador").IsKeyboardFocused.ShouldBeTrue();

        marco.Navigate(new Page());
        AplicacionDePrueba.Esperar();
        Presionar(marco, Key.F2).ShouldBeFalse();
    });

    // WPF puede acomodar la ventana después de atender el clic: el campo aún no estaría dibujado.
    [Fact]
    public void NuevoCliente_AunSinAcomodarLaVentana_SePuedeEscribirElNombre() => ConLaPagina((marco, vm) =>
    {
        vm.Editor.NuevoClienteCommand.Execute(null);

        Panel(marco).EscribirElNombre();

        AutomationProperties.GetName((DependencyObject)Keyboard.FocusedElement).ShouldBe("Nombre");
    });

    [Fact]
    public void NuevoCliente_QuedaListoParaEscribirElNombre() => ConLaPagina((marco, vm) =>
    {
        Tocar(Botones(marco).Single(b => Equals(b.Content, "Nuevo cliente")));

        Panel(marco).IsVisible.ShouldBeTrue();
        var nombre = Keyboard.FocusedElement.ShouldBeAssignableTo<TextBox>()!;
        AutomationProperties.GetName(nombre).ShouldBe("Nombre");
        Botones(Panel(marco)).Where(b => b.IsVisible).Select(b => b.Content).ShouldNotContain("Eliminar");
        Textos(Panel(marco)).Where(t => t.IsVisible).Select(t => t.Text).ShouldNotContain("Debe");

        // También si ya había un cliente a la vista.
        Tocar(Tarjetas(marco)[0]);
        Tocar(Botones(marco).Single(b => Equals(b.Content, "Nuevo cliente")));
        AutomationProperties.GetName((DependencyObject)Keyboard.FocusedElement).ShouldBe("Nombre");
    });

    [Fact]
    public void ElegirOtroCliente_MuestraElPanelDesdeArriba()
    {
        _historial.Compras = _ => [.. Enumerable.Range(1, 30).Select(i => Compra(Guid.CreateVersion7(), i))];

        ConLaPagina((marco, _) =>
        {
            Tocar(Tarjetas(marco)[0]);
            var panel = Descendientes<ScrollViewer>(Panel(marco)).Single(s => s.Name == "Desplazamiento");
            panel.ScrollToEnd();
            AplicacionDePrueba.Esperar();
            panel.VerticalOffset.ShouldBeGreaterThan(0);

            Tocar(Tarjetas(marco)[1]);

            panel.VerticalOffset.ShouldBe(0);
        });
    }

    // 562: el alto que le queda a la página en una ventana de 900 x 600.
    [Fact]
    public void ConMuchasComprasYUnAviso_LosBotonesSiguenALaVista()
    {
        _historial.Compras = _ => [.. Enumerable.Range(1, 30).Select(i => Compra(Guid.CreateVersion7(), i))];

        ConLaPagina((marco, vm) =>
        {
            marco.Height = 562;
            Tocar(Tarjetas(marco)[0]);
            _clientes.Error = "Ya existe un cliente llamado \"Marta\". Agregue el apellido o una seña para distinguirlos.";
            vm.Editor.GuardarCommand.Execute(null);
            AplicacionDePrueba.Esperar();

            vm.Editor.Aviso.EstaVisible.ShouldBeTrue();
            foreach (string boton in Acciones)
            {
                var b = Botones(Panel(marco)).Single(b => Equals(b.Content, boton));
                b.TranslatePoint(new Point(0, b.ActualHeight), marco).Y.ShouldBeLessThanOrEqualTo(marco.ActualHeight, boton);
            }
        });
    }

    [Theory]
    [InlineData(0, "BrochaTextoTitulo")]
    [InlineData(2, "SystemFillColorCriticalBrush")]
    public void MasDeTreintaDias_VaEnRojoSoloSiHay(int vencidos, string brocha)
    {
        _clientes.Vencidos = vencidos;

        ConLaPagina((marco, _) =>
        {
            var cifra = Textos(marco).Single(t => t.Name == "CifraDeVencidos");

            cifra.Text.ShouldBe($"{vencidos}");
            ((SolidColorBrush)cifra.Foreground).Color
                .ShouldBe(((SolidColorBrush)System.Windows.Application.Current.FindResource(brocha)).Color);
        });
    }

    private void ConLaPagina(Action<Frame, ClientesViewModel> prueba, double ancho = 818, double alto = 660) =>
        Abrir(aplicacion, _clientes, _historial, prueba, ancho, alto);
}
