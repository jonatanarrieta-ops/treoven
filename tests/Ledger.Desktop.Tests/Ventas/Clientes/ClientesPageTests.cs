using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Tests.Ventas.Lista;
using Ledger.Desktop.Ventas;
using Ledger.Desktop.Ventas.Clientes;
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
        MuchosClientes(2000);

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

    // Al abrir el panel caben menos columnas y la tarjeta cambia de fila.
    [Fact]
    public void LaTarjetaElegida_SigueALaVistaYConElFoco()
    {
        MuchosClientes(300);

        ConLaPagina((marco, vm) =>
        {
            Deslizar(marco, 4000);
            var elegida = Tarjetas(marco).First(t => EstaALaVista(marco, t));
            var cliente = (TarjetaDeCliente)elegida.DataContext;
            elegida.Focus();

            Tocar(elegida);
            LaElegida(marco, cliente).IsKeyboardFocused.ShouldBeTrue();

            vm.Editor.GuardarCommand.Execute(null);
            AplicacionDePrueba.Esperar();
            LaElegida(marco, cliente);

            vm.Editor.CerrarCommand.Execute(null);
            AplicacionDePrueba.Esperar();
            LaElegida(marco, cliente);
        });
    }

    // Al cambiar el ancho cambian las columnas y la elegida pasa a otra fila.
    [Fact]
    public void CambiarElAnchoDeLaVentana_ConElPanelAbierto_NoPierdeLaElegida()
    {
        MuchosClientes(300);

        ConLaPagina((marco, _) =>
        {
            Deslizar(marco, 4000);
            var elegida = Tarjetas(marco).First(t => EstaALaVista(marco, t));
            var cliente = (TarjetaDeCliente)elegida.DataContext;
            Tocar(elegida);

            marco.Width = 818;
            AplicacionDePrueba.Esperar();
            LaElegida(marco, cliente);

            marco.Width = 1500;
            AplicacionDePrueba.Esperar();
            LaElegida(marco, cliente);
        }, 1500);
    }

    // Con menos alto la fila de la elegida queda por debajo del borde, aunque las columnas no cambien.
    [Fact]
    public void CambiarSoloElAltoDeLaVentana_ConElPanelAbierto_NoPierdeLaElegida()
    {
        MuchosClientes(300);

        ConLaPagina((marco, _) =>
        {
            marco.Height = 862;
            AplicacionDePrueba.Esperar();
            Tocar(Tarjetas(marco)[0]);
            Deslizar(marco, 4000);
            var elegida = Tarjetas(marco).Last(t => EstaALaVista(marco, t));
            var cliente = (TarjetaDeCliente)elegida.DataContext;
            Tocar(elegida);

            marco.Height = 562;
            AplicacionDePrueba.Esperar();

            LaElegida(marco, cliente);
        }, alto: 900);
    }

    // El aviso le quita alto a la lista, pero la ventana es la misma: lo que se estaba mirando no se mueve.
    [Fact]
    public void AlAparecerUnAviso_LaListaNoSeDesliza()
    {
        MuchosClientes(300);

        ConLaPagina((marco, vm) =>
        {
            Tocar(Tarjetas(marco)[0]);
            Deslizar(marco, 4000);
            double alto = ListaDe(marco).ActualHeight;

            vm.Editor.Aviso.MostrarError("No se pudo guardar.");
            AplicacionDePrueba.Esperar();

            ListaDe(marco).ActualHeight.ShouldBeLessThan(alto);
            Barra(marco).VerticalOffset.ShouldBe(4000);
        });
    }

    [Fact]
    public void ALaPersonaSeLeHablaDeUsted() => ConLaPagina((marco, _) =>
        Textos(marco).Select(t => t.Text).ShouldContain("Le deben"));

    [Fact]
    public void TocarUnaTarjetaQueSeVe_NoMueveLaLista()
    {
        MuchosClientes(300);

        ConLaPagina((marco, vm) =>
        {
            Tocar(Tarjetas(marco)[0]);
            Deslizar(marco, 4000);
            var otra = Tarjetas(marco).Last(t => EstaALaVista(marco, t));

            Tocar(otra);

            Barra(marco).VerticalOffset.ShouldBe(4000);
        });
    }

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

    // Los que más deben van primero: quedarse a mitad de la lista los escondería.
    [Fact]
    public void AlCambiarElFiltro_LaListaVuelveArriba()
    {
        MuchosClientes(200);

        ConLaPagina((marco, vm) =>
        {
            Deslizar(marco, 400);

            vm.SoloQueDeben = true;
            AplicacionDePrueba.Esperar();

            Barra(marco).VerticalOffset.ShouldBe(0);
        });
    }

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

    private void MuchosClientes(int cuantos)
    {
        _clientes.Todos.Clear();
        _clientes.Todos.AddRange(Enumerable.Range(0, cuantos).Select(i => Cliente(
            Guid.CreateVersion7(), i % 2 == 0 ? $"Ana {i}" : $"Un cliente con un nombre tan largo que no cabe en su tarjeta {i}",
            i < cuantos / 2 ? Deuda(1_250_000m, 2_000_000m) : null)));
    }

    private void ConLaPagina(Action<Frame, ClientesViewModel> prueba, double ancho = 818, double alto = 660) => aplicacion.Ejecutar(() =>
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var reloj = new RelojFijo(Ahora);
        var editor = new EditorDeClienteViewModel(
            _clientes, _historial, new DialogosFalsos(), new NavegadorFalso(), new VentaPorAbrir(), reloj);
        var vm = new ClientesViewModel(_clientes, editor, reloj);
        var marco = new Frame { NavigationUIVisibility = System.Windows.Navigation.NavigationUIVisibility.Hidden, Width = ancho };
        var ventana = new Window { Content = marco, Width = ancho + 40, Height = alto };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            marco.Navigate(new ClientesPage(vm));
            AplicacionDePrueba.Esperar();
            prueba(marco, vm);
        }
        finally
        {
            ventana.Close();
        }
    });
}
