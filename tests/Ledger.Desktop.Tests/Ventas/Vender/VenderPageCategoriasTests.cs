using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Ledger.Application.Productos;
using Ledger.Desktop.Common;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Ventas.Vender;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;
using static Ledger.Desktop.Tests.Ventas.Vender.PantallaDeVender;

namespace Ledger.Desktop.Tests.Ventas.Vender;

// Que ninguna categoría quede escondida sin que se note.
[Collection(nameof(AplicacionDePrueba))]
public sealed class VenderPageCategoriasTests(AplicacionDePrueba aplicacion)
{
    private readonly ProductosFalsos _productos = new();

    // 818 x 562: lo que le queda a la página en una ventana de 900 x 600.
    [Fact]
    public void EnLaVentanaMasPequena_SeVenTodasEnteras()
    {
        LlenarCategorias("Camisetas", "Suéteres", "Jeans", "Bermudas", "Vestidos", "Ropa interior", "Gorras", "Accesorios");

        ConLaPagina((marco, _) =>
        {
            (marco.Width, marco.Height) = (818, 562);
            AplicacionDePrueba.Esperar();

            var filtros = Filtros(marco);
            filtros.Count.ShouldBe(9);
            filtros.ShouldAllBe(f => SeVeEntera(f));
        });
    }

    [Fact]
    public void ConMuchas_LaElegidaSigueALaVistaYQuedaSitioParaLosProductos()
    {
        LlenarCategorias([.. Enumerable.Range(1, 40).Select(i => $"Categoría {i}")]);

        ConLaPagina((marco, vm) =>
        {
            (marco.Width, marco.Height) = (1018, 562);
            AplicacionDePrueba.Esperar();
            vm.Categorias[25].EsElegida = true;
            AplicacionDePrueba.Esperar();
            SeVeEntera(Elegida(marco)).ShouldBeTrue("Al elegirla.");

            marco.Width = 818;
            AplicacionDePrueba.Esperar();
            SeVeEntera(Elegida(marco)).ShouldBeTrue("Al achicar la ventana.");

            Ir(marco, new Page());
            Ir(marco, new VenderPage(vm));
            SeVeEntera(Elegida(marco)).ShouldBeTrue("Al volver de otra pantalla.");

            Zona(Elegida(marco)).ActualHeight.ShouldBeLessThan(100);
        });
    }

    private void LlenarCategorias(params string[] nombres)
    {
        _productos.Categorias.Clear();
        _productos.Categorias.AddRange(nombres.Select(n => new OpcionDeLista(Guid.CreateVersion7(), n)));
    }

    private static List<RadioButton> Filtros(Frame marco) =>
        [.. Descendientes<RadioButton>(marco).Where(r => r.DataContext is OpcionDeFiltro<Guid?>)];

    private static RadioButton Elegida(Frame marco) => Filtros(marco).Single(f => f.IsChecked == true);

    private static ScrollViewer Zona(RadioButton filtro)
    {
        DependencyObject padre = filtro;
        while (padre is not ScrollViewer { Name: "ZonaDeCategorias" })
        {
            padre = VisualTreeHelper.GetParent(padre);
        }

        return (ScrollViewer)padre;
    }

    private static bool SeVeEntera(RadioButton filtro)
    {
        var zona = Zona(filtro);
        var lugar = filtro.TransformToAncestor(zona).TransformBounds(new Rect(filtro.RenderSize));
        return new Rect(-0.5, -0.5, zona.ActualWidth + 1, zona.ActualHeight + 1).Contains(lugar);
    }

    private void ConLaPagina(Action<Frame, VenderViewModel> prueba) => Abrir(aplicacion, new VentasFalsas(), _productos, prueba);
}
