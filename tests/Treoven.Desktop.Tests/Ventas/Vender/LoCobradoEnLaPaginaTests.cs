using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Treoven.Application.Productos;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Desktop.Ventas.Vender;
using static Treoven.Desktop.Tests.Dobles.ArbolVisual;
using static Treoven.Desktop.Tests.Dobles.TamanoDePagina;
using static Treoven.Desktop.Tests.Dobles.TextosDibujados;
using static Treoven.Desktop.Tests.Ventas.Vender.PantallaDeVender;

namespace Treoven.Desktop.Tests.Ventas.Vender;

[Collection(nameof(AplicacionDePrueba))]
public sealed class LoCobradoEnLaPaginaTests(AplicacionDePrueba aplicacion)
{
    private static readonly string MetodoDeSesenta = "Transferencia a la cuenta de ahorros del negocio principal 01".PadRight(60)[..60];

    private readonly VentasFalsas _ventas = new();
    private readonly ProductosFalsos _productos = new();
    private readonly RecibosFalsos _recibos = new();

    [Fact]
    public void TrasCobrar_ElFocoQuedaEnElBuscadorYTabLlegaACopiar() => ConLaPagina((marco, vm) =>
    {
        Vender(marco, "LIB-01");

        Buscador(marco).IsKeyboardFocused.ShouldBeTrue();
        const int Sobran = 12;
        for (int i = 0; i < Sobran && Keyboard.FocusedElement is not Button { Content: "Copiar para WhatsApp" }; i++)
        {
            Teclado.Presionar(Key.Tab);
        }

        LectorDePantalla.NombreDelEnfocado().ShouldBe("Copiar para WhatsApp");
        Teclado.Presionar(Key.Enter);
        AplicacionDePrueba.Esperar();
        _recibos.Sistema.Copiados.ShouldBe([RecibosFalsos.Ruta]);
        EstanCompletos(Panel(marco), "Copiado. Péguelo en el chat con Ctrl + V.");
    });

    [Fact]
    public void TrasCobrarLoBuscado_LaVitrinaSeAcomodaAntesDeDarleElFocoAlBuscador() => ConLaPagina((marco, vm) =>
    {
        vm.Texto = "libreta";
        AplicacionDePrueba.Esperar();
        vm.AgregarCommand.Execute(vm.Productos[0]);
        AplicacionDePrueba.Esperar();
        var ficha = Descendientes<Button>(marco).Single(b => b.DataContext is ProductoEnVitrina);
        ficha.Focus().ShouldBeTrue();
        int fichas = 0;
        Buscador(marco).GotKeyboardFocus += (_, _) =>
            fichas = Descendientes<Button>(marco).Count(b => b.DataContext is ProductoEnVitrina);

        vm.CobrarCommand.Execute(null);

        Buscador(marco).IsKeyboardFocused.ShouldBeTrue();
        fichas.ShouldBe(2);
    });

    [Fact]
    public void TrasCobrar_OcupaElSitioDeLaVentaSinCorrerLaVitrina() => ConLaPagina((marco, vm) =>
    {
        vm.AgregarCommand.Execute(vm.Productos[0]);
        AplicacionDePrueba.Esperar();
        var antes = LugaresDeLasFichas(marco);
        Panel(marco).IsVisible.ShouldBeFalse();
        Texto(marco, "Esta venta").IsVisible.ShouldBeTrue();

        Teclado.Presionar(Key.F12);
        AplicacionDePrueba.Esperar();

        LugaresDeLasFichas(marco).ShouldBe(antes);
        Panel(marco).IsVisible.ShouldBeTrue();
        Texto(marco, "Esta venta").IsVisible.ShouldBeFalse();
        Descendientes<Button>(marco).Single(b => b.Name == "BotonCobrar").IsVisible.ShouldBeFalse();
        EstanCompletos(
            Panel(marco), "Venta N° 7 cobrada", "$ 48.000", "De contado, en efectivo", "Recibo N° 7", "Si el cliente lo pide", "Tirilla",
            "Media carta", "Copiar para WhatsApp", "Abrir", "Ver en la carpeta", "Toque un producto para empezar otra venta.");

        vm.AgregarCommand.Execute(vm.Productos[1]);
        AplicacionDePrueba.Esperar();
        Panel(marco).IsVisible.ShouldBeFalse();
        Descendientes<Button>(marco).Single(b => b.Name == "BotonCobrar").IsVisible.ShouldBeTrue();
    });

    [Theory]
    [InlineData(AnchoGrande, AltoGrande)]
    [InlineData(AnchoChico, AltoChico)]
    public void ConMillonesYTextosLargos_TodoSeLeeEnteroYSinDeslizar(double ancho, double alto)
    {
        _productos.Todos[0] = _productos.Todos[0] with { PrecioVenta = 12_500_000m };
        _ventas.Opciones = _ventas.Opciones with { MetodosPago = [new OpcionDeLista(VentasFalsas.Efectivo, MetodoDeSesenta)] };
        _recibos.Configuracion.Lectura = Task.FromException(new InvalidOperationException());
        ConLaPagina(
            (marco, vm) =>
            {
                vm.Cobro.Cliente = string.Concat(Enumerable.Repeat("María Fernanda ", 8)).Trim();
                Vender(marco, "LIB-01");

                var panel = Panel(marco);
                EstanCompletos(panel, "Venta N° 7 cobrada", "$ 12.500.000", "Copiar para WhatsApp", "Abrir", "Ver en la carpeta");
                SeLeeEntero(panel, Texto(panel, $"De contado, con {MetodoDeSesenta}"));
                SeLeeEntero(panel, Texto(panel, vm.Recibo.Mensaje));
                Descendientes<ScrollViewer>(panel).First().ScrollableHeight.ShouldBe(0);
            },
            ancho,
            alto);
    }

    [Fact]
    public void SinPoderGuardarElPdf_SeLeeEnteroPorQueYSinDeslizar()
    {
        _productos.Todos[0] = _productos.Todos[0] with { PrecioVenta = 12_500_000m };
        _ventas.Opciones = _ventas.Opciones with { MetodosPago = [new OpcionDeLista(VentasFalsas.Efectivo, MetodoDeSesenta)] };
        _recibos.Error = new IOException();
        ConLaPagina(
            (marco, vm) =>
            {
                Vender(marco, "LIB-01");
                vm.Recibo.AbrirCommand.Execute(null);
                AplicacionDePrueba.Esperar();

                var panel = Panel(marco);
                SeLeeEntero(panel, Texto(panel, vm.Recibo.Mensaje));
                EstanCompletos(panel, "Copiar para WhatsApp", "Abrir", "Ver en la carpeta");
                Descendientes<ScrollViewer>(panel).First().ScrollableHeight.ShouldBe(0);
            },
            AnchoChico,
            AltoChico);
    }

    [Fact]
    public void ACreditoConMillones_LaCuentaSeLeeEntera()
    {
        _productos.Todos[0] = _productos.Todos[0] with { PrecioVenta = 12_500_000m };
        ConLaPagina(
            (marco, vm) =>
            {
                vm.Cobro.Cliente = "Laura";
                vm.Cobro.EsCredito = true;
                vm.Cobro.Abono = "10.250.000";
                Vender(marco, "LIB-01");

                var panel = Panel(marco);
                SeLeeEntero(panel, Texto(panel, "A crédito: abonó $\u00a010.250.000 y debe $\u00a02.250.000"));
            },
            AnchoChico,
            AltoChico);
    }

    [Fact]
    public void ElTotalMasGrande_SeAchicaYNoSeSale()
    {
        _productos.Todos[0] = _productos.Todos[0] with { PrecioVenta = 999_999_999_999m };
        ConLaPagina(
            (marco, _) =>
            {
                Vender(marco, "LIB-01");

                var total = Descendientes<Viewbox>(Panel(marco)).Single();
                Texto(total, "$ 999.999.999.999").IsVisible.ShouldBeTrue();
                total.TranslatePoint(new Point(total.ActualWidth, 0), Panel(marco)).X.ShouldBeLessThanOrEqualTo(Panel(marco).ActualWidth);
            },
            AnchoChico,
            AltoChico);
    }

    [Fact]
    public void ElMarcoDeFocoDeCadaBoton_SaleEntero() => ConLaPagina(
        (marco, _) =>
        {
            Vender(marco, "LIB-01");

            var panel = Panel(marco);
            var controles = Descendientes<RadioButton>(panel).Concat<Control>(Descendientes<Button>(panel).Where(b => b.IsVisible)).ToList();
            controles.Select(AutomationProperties.GetName).ShouldBe(
                ["Formato del recibo: tirilla", "Formato del recibo: media carta", "", "Abrir el recibo", "Mostrar el recibo en la carpeta"]);
            foreach (var control in controles)
            {
                control.Focus().ShouldBeTrue();
                AplicacionDePrueba.Esperar();
                MarcoDeFoco.EstaCompleto(control, panel);
            }
        },
        AnchoChico,
        AltoChico);

    [Theory]
    [InlineData(AnchoGrande, AltoGrande)]
    [InlineData(AnchoChico, AltoChico)]
    public void TresVentasSeguidas_SoloConElTeclado(double ancho, double alto) => ConLaPagina(
        (marco, vm) =>
        {
            foreach (var (codigo, total) in new[] { ("LIB-01", "$ 48.000"), ("TER-01", "$ 18.000"), ("LIB-01", "$ 48.000") })
            {
                Vender(marco, codigo);

                vm.Cobrada!.Total.ShouldBe(total);
                Panel(marco).IsVisible.ShouldBeTrue();
                Buscador(marco).IsKeyboardFocused.ShouldBeTrue();
            }

            _ventas.Llamadas.ShouldBe(3);
        },
        ancho,
        alto);

    [Fact]
    public void TrasCobrar_ElLectorDePantallaDiceQueSeCobroCuantoYComo() => ConLaPagina((marco, _) =>
    {
        const string Frase = "Venta N° 7 cobrada: $ 48.000. De contado, en efectivo.";

        LectorDePantalla.LoQueAvisa(Window.GetWindow(marco), Frase, () => Vender(marco, "LIB-01")).ShouldContain(Frase);
    });

    [Fact]
    public void AbrirYVerEnLaCarpeta_MidenLoMismo() => ConLaPagina((marco, _) =>
    {
        Vender(marco, "LIB-01");

        var botones = Descendientes<Button>(Panel(marco)).ToList();
        var (copiar, abrir, carpeta) = (botones[0], botones[1], botones[2]);
        abrir.ActualWidth.ShouldBe(carpeta.ActualWidth, 0.5);
        double Derecha(Button b) => b.TranslatePoint(new Point(b.ActualWidth, 0), marco).X;
        Derecha(carpeta).ShouldBe(Derecha(copiar), 0.5);
        (carpeta.TranslatePoint(default, marco).X - Derecha(abrir)).ShouldBe(7, 0.5);
    });

    [Fact]
    public void AlSalirDeVender_SeOlvidaYNoSeCopiaNada() => ConLaPagina((marco, vm) =>
    {
        Vender(marco, "LIB-01");
        var demora = new TaskCompletionSource();
        _recibos.Demora = demora.Task;
        vm.Recibo.CopiarCommand.Execute(null);

        Ir(marco, new Page());
        demora.SetResult();
        AplicacionDePrueba.Esperar();
        _recibos.Sistema.Copiados.ShouldBeEmpty();

        Ir(marco, new VenderPage(vm));
        Panel(marco).IsVisible.ShouldBeFalse();
        Texto(marco, "Esta venta").IsVisible.ShouldBeTrue();
    });

    private static void Vender(Frame marco, string codigo)
    {
        Buscador(marco).Focus();
        Buscador(marco).Text = codigo;
        Teclado.Presionar(Key.Enter);
        Teclado.Presionar(Key.F12);
        AplicacionDePrueba.Esperar();
    }

    private static TextBox Buscador(Frame marco) => Descendientes<TextBox>(marco).Single(t => t.Name == "Buscador");

    private static PanelDeVentaCobrada Panel(Frame marco) => Descendientes<PanelDeVentaCobrada>(marco).Single();

    private static TextBlock Texto(DependencyObject donde, string texto) =>
        Descendientes<TextBlock>(donde).Single(t => t.Text == texto);

    private static List<Point> LugaresDeLasFichas(Frame marco) =>
        [.. Descendientes<Button>(marco).Where(b => b.DataContext is ProductoEnVitrina).Select(b => b.TranslatePoint(default, marco))];

    private void ConLaPagina(
        Action<Frame, VenderViewModel> prueba, double ancho = AnchoGrande, double alto = AltoGrande) => Abrir(
        aplicacion,
        _ventas,
        _productos,
        (marco, vm) =>
        {
            var ventana = Window.GetWindow(marco);
            (ventana.Width, ventana.Height) = (ancho, alto);
            AplicacionDePrueba.Esperar();
            prueba(marco, vm);
        },
        recibos: _recibos);
}
