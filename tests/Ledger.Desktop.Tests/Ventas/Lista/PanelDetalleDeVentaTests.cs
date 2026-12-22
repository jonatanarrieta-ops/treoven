using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Ventas.Lista;
using static Ledger.Desktop.Tests.Ventas.Lista.DatosDeVentas;

namespace Ledger.Desktop.Tests.Ventas.Lista;

// El detalle con el ancho que le queda en una ventana de 900 x 600.
[Collection(nameof(AplicacionDePrueba))]
public sealed class PanelDetalleDeVentaTests(AplicacionDePrueba aplicacion)
{
    private const double AnchoEn900 = 382;

    private static readonly DateTimeOffset Ahora = new(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(-5));

    private static readonly string[] Cifras =
    [
        "$ 125.250.000", "Pagado $ 125.250.000", "Falta $ 125.250.000", "Comisión (12,5 %)", "$ 31.312.500", "$ 219.187.500", "$ 250.500.000",
        "Saldar $ 125.250.000", "Guardar abono", "Corregir", "Anular",
    ];

    private readonly ConsultaFalsa _consulta = new();

    [Fact]
    public void SaldoMuyGrande_NingunaCifraSeCorta()
    {
        _consulta.AlLeer = v => v with
        {
            Cliente = "Luisa Fernanda Pérez Castañeda de los Ríos",
            Bruto = 250_500_000m,
            Saldo = 125_250_000m,
            PorcentajeComision = 12.5m,
            Comision = 31_312_500m,
            Lineas = [new LineaVendida(Guid.CreateVersion7(), "Chaqueta de cuero legítimo forrada en lana", 1, 125_250_000m, null)],
        };

        ConElPanel((panel, detalle) =>
        {
            detalle.AbrirCommand.Execute(FormularioDeVenta.Abono);
            AplicacionDePrueba.Esperar();

            var textos = Descendientes<TextBlock>(panel).Where(t => t.IsVisible).ToList();
            foreach (string cifra in Cifras)
            {
                var encontrados = textos.Where(t => t.Text == cifra).ToList();
                encontrados.ShouldNotBeEmpty(cifra);
                foreach (var texto in encontrados)
                {
                    texto.ActualWidth.ShouldBeGreaterThanOrEqualTo(AnchoNatural(texto) - 0.5, cifra);
                    texto.TranslatePoint(new Point(texto.ActualWidth, 0), panel).X.ShouldBeLessThanOrEqualTo(panel.ActualWidth, cifra);
                }
            }
        });
    }

    [Fact]
    public void AbrirUnFormulario_LoDejaListoParaEscribir() => ConElPanel((panel, detalle) =>
    {
        detalle.AbrirCommand.Execute(FormularioDeVenta.Abono);
        AplicacionDePrueba.Esperar();

        var campo = Descendientes<TextBox>(panel).Single(t => AutomationProperties.GetName(t) == "Cuánto abona");
        campo.IsKeyboardFocusWithin.ShouldBeTrue();
        Descendientes<FormularioDeCorreccion>(panel).Single().IsVisible.ShouldBeFalse();
    });

    [Fact]
    public void ElegirOtraVenta_LaMuestraDesdeArriba() => ConElPanel((panel, detalle) =>
    {
        var desplazamiento = Descendientes<ScrollViewer>(panel).Single(s => s.Name == "Desplazamiento");
        detalle.AbrirCommand.Execute(FormularioDeVenta.Correccion);
        AplicacionDePrueba.Esperar();
        desplazamiento.VerticalOffset.ShouldBeGreaterThan(0);

        detalle.CargarAsync(VentaUno).IsCompleted.ShouldBeTrue();
        AplicacionDePrueba.Esperar();

        detalle.Venta!.Id.ShouldBe(VentaUno);
        desplazamiento.VerticalOffset.ShouldBe(0);
    }, alto: 350);

    // La lista desplegable escribe en el ViewModel al vaciarse y al llenarse.
    [Fact]
    public void Corregir_MuestraLosDatosDeLaVentaYNoLosCambia() => ConElPanel((_, detalle) =>
    {
        detalle.AbrirCommand.Execute(FormularioDeVenta.Correccion);
        AplicacionDePrueba.Esperar();

        detalle.Correccion.TieneCambios.ShouldBeFalse();
        detalle.Correccion.Cliente.ShouldBe("Laura");
    });

    [Fact]
    public void Foto_SoloSePuedeAmpliarSiLaHay()
    {
        _consulta.AlLeer = v => v with { Lineas = [v.Lineas[0], v.Lineas[0] with { Producto = "Termo", ImagenId = null }] };

        ConElPanel((panel, _) => Descendientes<Button>(panel)
            .Where(b => b.Content is FotoDeProducto)
            .Select(b => (AutomationProperties.GetName(b), b.IsEnabled))
            .ShouldBe([("Ver la foto de Libreta larga", true), ("Ver la foto de Termo", false)]));
    }

    [Fact]
    public void VentaAnulada_NoOfreceAccionesNiDiceQueFalta()
    {
        _consulta.AlLeer = v => v with
        {
            Anulada = true, FechaAnulacion = new DateTime(2026, 12, 15, 9, 30, 0), MotivoAnulacion = "Devolvió el producto",
        };

        ConElPanel((panel, _) =>
        {
            var textos = Descendientes<TextBlock>(panel).Where(t => t.IsVisible).Select(t => t.Text).ToList();
            textos.ShouldContain("Anulada · Hoy, 9:30 a.\u00a0m.");
            textos.ShouldContain("Devolvió el producto");
            textos.ShouldNotContain("Saldo pendiente");
            Descendientes<Button>(panel).Where(b => b.IsVisible && b.Content is string).ShouldBeEmpty();
        });
    }

    private void ConElPanel(Action<PanelDetalleDeVenta, DetalleVentaViewModel> prueba, double alto = 600) => aplicacion.Ejecutar(() =>
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var detalle = new DetalleVentaViewModel(
            _consulta, new VentasFalsas(), new CobrosFalsos(), new ImagenesFalsas(), new DialogosFalsos(), new RelojFijo(Ahora));
        var panel = new PanelDetalleDeVenta { DataContext = detalle, Width = AnchoEn900 };
        panel.SetResourceReference(Control.FontFamilyProperty, "FuenteInterfaz");
        var ventana = new Window { Content = panel, Width = 500, Height = alto };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            detalle.CargarAsync(VentaDos).IsCompleted.ShouldBeTrue();
            AplicacionDePrueba.Esperar();
            prueba(panel, detalle);
        }
        finally
        {
            ventana.Close();
        }
    });

    private static double AnchoNatural(TextBlock texto)
    {
        var copia = new TextBlock
        {
            Text = texto.Text, FontFamily = texto.FontFamily, FontSize = texto.FontSize, FontWeight = texto.FontWeight,
        };
        copia.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return copia.DesiredSize.Width;
    }

    private static IEnumerable<T> Descendientes<T>(DependencyObject raiz) =>
        Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(raiz))
            .Select(i => VisualTreeHelper.GetChild(raiz, i))
            .SelectMany(h => h is T encontrado ? Descendientes<T>(h).Prepend(encontrado) : Descendientes<T>(h));
}
