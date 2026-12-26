using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Ivranoq.Application.Productos;
using Ivranoq.Desktop.Common;
using Ivranoq.Desktop.Tests.Dobles;
using Ivranoq.Desktop.Ventas.Vender;
using static Ivranoq.Desktop.Tests.Dobles.ArbolVisual;
using static Ivranoq.Desktop.Tests.Dobles.TamanoDePagina;
using static Ivranoq.Desktop.Tests.Ventas.Vender.PantallaDeVender;

namespace Ivranoq.Desktop.Tests.Ventas.Vender;

[Collection(nameof(AplicacionDePrueba))]
public sealed class VenderPageCategoriasTests(AplicacionDePrueba aplicacion)
{
    private readonly ProductosFalsos _productos = new();

    [Fact]
    public void EnLaVentanaMasPequena_SeVenTodasEnteras()
    {
        LlenarCategorias("Camisetas", "Suéteres", "Jeans", "Bermudas", "Vestidos", "Ropa interior", "Gorras", "Accesorios");

        ConLaPagina((marco, _) =>
        {
            (marco.Width, marco.Height) = (AnchoChico, AltoChico);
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
            (marco.Width, marco.Height) = (AnchoGrande, AltoChico);
            AplicacionDePrueba.Esperar();
            vm.Categorias[25].EsElegida = true;
            AplicacionDePrueba.Esperar();
            SeVeEntera(Elegida(marco)).ShouldBeTrue("Al elegirla.");

            marco.Width = AnchoChico;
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
