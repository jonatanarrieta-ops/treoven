using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Ledger.Desktop.Common;
using Ledger.Desktop.Tests.Dobles;
using static Ledger.Desktop.Tests.Compras.VentanaDeCompraAbierta;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;
using static Ledger.Desktop.Tests.Dobles.TextosDibujados;
using ProductosFalsos = Ledger.Desktop.Tests.Ventas.Vender.ProductosFalsos;

namespace Ledger.Desktop.Tests.Compras;

// Lo que se ve de "Nueva compra": en su tamaño más pequeño y en el de la ventana principal.
[Collection(nameof(AplicacionDePrueba))]
public sealed class VentanaNuevaCompraVistaTests(AplicacionDePrueba aplicacion)
{
    private const string NombreLargo = "Chaqueta de cuero legítimo forrada en lana de oveja, producto de temporada";

    [Theory]
    [InlineData(900, 600)]
    [InlineData(1100, 700)]
    public void ElTotalYLosBotones_NoSeMueven(double ancho, double alto) => Abrir(
        aplicacion,
        abierta =>
        {
            var antes = Sitios(abierta);

            VentanaNuevaCompraTests.AgregarTodos(abierta);
            abierta.Con<ScrollViewer>("ZonaDeLineas").ScrollableHeight.ShouldBeGreaterThan(0);
            Sitios(abierta).ShouldBe(antes);

            // Con un error en los cargos los datos ya no caben: se deslizan ellos.
            abierta.Vm.Cargos = "abc";
            abierta.Vm.Lineas[0].TextoCantidad = "0";
            abierta.Vm.GuardarCommand.Execute(null);
            AplicacionDePrueba.Esperar();
            Sitios(abierta).ShouldBe(antes);

            var ventana = (FrameworkElement)abierta.Ventana.Content;
            var cancelar = abierta.Con<Button>("Cancelar");
            cancelar.TranslatePoint(new Point(0, cancelar.ActualHeight), ventana).Y.ShouldBeLessThan(ventana.ActualHeight);
        },
        ancho,
        alto,
        productos => Llenar(productos, 30));

    [Theory]
    [InlineData(900, 600)]
    [InlineData(1100, 700)]
    public void ConMillones_NoSeCortaNingunaCifra(double ancho, double alto) => Abrir(
        aplicacion,
        abierta =>
        {
            VentanaNuevaCompraTests.AgregarTodos(abierta);
            (abierta.Vm.Lineas[0].TextoCantidad, abierta.Vm.Lineas[0].TextoCosto) = ("1250", "12.500.000,55");
            (abierta.Vm.Lineas[1].TextoCantidad, abierta.Vm.Lineas[1].TextoCosto) = ("999999", "9.000");
            abierta.Vm.Cargos = "12.500.000";
            AplicacionDePrueba.Esperar();

            var lineas = abierta.Con<ItemsControl>("Lineas");
            EstanCompletos(lineas, "$ 15.625.000.687,50", "$ 8.999.991.000");
            EstanCompletos(
                abierta.Con<StackPanel>("Pie"),
                "1.001.249 unidades", "$ 24.624.991.687,50", "$ 12.500.000", "$ 24.637.491.687,50");
            foreach (var campo in Descendientes<TextBox>(lineas))
            {
                campo.ExtentWidth.ShouldBeLessThanOrEqualTo(campo.ViewportWidth, campo.Text);
            }

            // El nombre es lo que cede, y termina en puntos.
            Descendientes<TextBlock>(lineas).Where(t => t.Text.StartsWith(NombreLargo, StringComparison.Ordinal))
                .ShouldAllBe(t => t.ActualWidth > 60 && t.TextTrimming == TextTrimming.CharacterEllipsis);
        },
        ancho,
        alto,
        productos => Llenar(productos, 2));

    [Fact]
    public void LosResultados_ConMilProductos_SoloDibujanLosQueSeVen() => Abrir(
        aplicacion,
        abierta =>
        {
            abierta.Buscador.Text = "producto";
            AplicacionDePrueba.Esperar();

            abierta.Vm.Resultados.Count.ShouldBe(1000);
            var panel = abierta.Con<Border>("PanelDeResultados");
            Descendientes<Button>(panel).Count().ShouldBeInRange(1, 30);
            panel.ActualHeight.ShouldBeLessThan(319);
        },
        preparar: productos => Llenar(productos, 1000));

    [Fact]
    public void SinResultados_LoDiceEnVezDeInvitarABuscar() => Abrir(aplicacion, abierta =>
    {
        var invitacion = Descendientes<EstadoVacio>(abierta.Ventana).Single();
        invitacion.IsVisible.ShouldBeTrue();

        abierta.Buscador.Text = "zapato";
        AplicacionDePrueba.Esperar();

        // La invitación a buscar se asomaría por debajo de los resultados.
        invitacion.IsVisible.ShouldBeFalse();

        Textos(abierta.Con<Border>("PanelDeResultados")).ShouldBe(["Ningún producto con esa búsqueda."]);
    });

    [Fact]
    public void UnaLineaMala_LoDiceDebajo() => Abrir(aplicacion, abierta =>
    {
        abierta.Agregar("libreta");
        abierta.Campo(0, "Costo").Text = "";
        AplicacionDePrueba.Esperar();

        EstanCompletos(abierta.Con<ItemsControl>("Lineas"), "Escriba el precio de compra por unidad, por ejemplo 15.600.", "$ 0");
    });

    [Fact]
    public void LosLectoresDePantalla_OyenResultadosYLineas() => Abrir(aplicacion, abierta =>
    {
        abierta.Buscador.Text = "-01";
        AplicacionDePrueba.Esperar();
        Nombres(abierta, "Resultados").ShouldBeSubsetOf(
        [
            "Agregar Libreta larga. Hay 3 en la tienda", "Agregar Termo nylon. Hay 5 en la tienda",
            "Libreta larga", "Termo nylon", "Hay 3 en la tienda", "Hay 5 en la tienda", "LL", "TN",
        ]);

        Presionar(Key.Enter);

        var lineas = Nombres(abierta, "Lineas");
        lineas.ShouldContain("Cantidad de Libreta larga");
        lineas.ShouldContain("Precio de compra por unidad de Libreta larga");
        lineas.ShouldContain("Quitar Libreta larga");
        lineas.ShouldNotContain(n => n.Contains("PorComprar"));
    });

    internal static void Llenar(ProductosFalsos productos, int cuantos)
    {
        var modelo = productos.Todos[0];
        productos.Todos.Clear();
        productos.Todos.AddRange(Enumerable.Range(1, cuantos).Select(i =>
            modelo with { Id = Guid.CreateVersion7(), Codigo = $"P{i}", Nombre = $"{NombreLargo} {i}" }));
    }

    private static List<Point> Sitios(VentanaDeCompraAbierta abierta) =>
    [
        .. new FrameworkElement[] { abierta.Con<StackPanel>("Pie"), abierta.Con<Button>("Guardar"), abierta.Con<Button>("Cancelar") }
            .Select(e => e.TranslatePoint(default, (UIElement)abierta.Ventana.Content)),
    ];

    private static List<string> Textos(DependencyObject raiz) =>
        [.. Descendientes<TextBlock>(raiz).Where(t => t.IsVisible).Select(t => t.Text)];

    private static List<string> Nombres(VentanaDeCompraAbierta abierta, string elemento) =>
        [.. LectorDePantalla.Leer(abierta.Ventana, elemento).Select(e => e.Nombre).Where(n => n.Length > 0)];
}
