using System.Windows;
using System.Windows.Controls;
using Ledger.Desktop.Caja;
using Ledger.Desktop.Common;
using Ledger.Desktop.Shell;
using Ledger.Desktop.Tests.Dobles;
using Microsoft.Extensions.Logging.Abstractions;
using Wpf.Ui.Controls;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;
using TextBlock = System.Windows.Controls.TextBlock;

namespace Ledger.Desktop.Tests.Shell;

[Collection(nameof(AplicacionDePrueba))]
public sealed class RielDeMenuTests(AplicacionDePrueba aplicacion)
{
    [Fact]
    public void Caja_VaEntreGastosYBalance()
    {
        var opciones = Menu().Opciones;
        int donde = opciones.ToList().FindIndex(o => o.Texto == "Caja");

        (opciones[donde].Icono, opciones[donde].Pagina).ShouldBe((SymbolRegular.Money24, typeof(CajaPage)));
        (opciones[donde - 1].Texto, opciones[donde + 1].Texto).ShouldBe(("Gastos", "Balance"));
    }

    // 562 es lo que queda bajo la barra de título en una ventana de 900 x 600; 662, en una de 1100 x 700.
    [Theory]
    [InlineData(562)]
    [InlineData(662)]
    public void LasDiezOpciones_CabenEnterasSinDeslizar(double alto) => aplicacion.Ejecutar(() =>
    {
        var riel = new RielDeMenu { DataContext = Menu(), Height = alto };
        var ventana = new Window { Content = riel, Width = 200, Height = alto + 60 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            var opciones = Descendientes<BotonDelRiel>(riel).ToList();
            opciones.Count.ShouldBe(10);
            Descendientes<ScrollViewer>(riel).Single().ScrollableHeight.ShouldBe(0);
            double abajo = 0;
            foreach (var opcion in opciones)
            {
                double arriba = opcion.TranslatePoint(default, riel).Y;
                arriba.ShouldBeGreaterThanOrEqualTo(abajo);
                abajo = arriba + opcion.ActualHeight;
                foreach (var parte in Descendientes<FrameworkElement>(opcion).Where(e => e is TextBlock or SymbolIcon))
                {
                    double y = parte.TranslatePoint(default, opcion).Y;
                    y.ShouldBeGreaterThanOrEqualTo(0);
                    (y + parte.ActualHeight).ShouldBeLessThanOrEqualTo(opcion.ActualHeight);
                }
            }

            abajo.ShouldBeLessThanOrEqualTo(alto);
        }
        finally
        {
            ventana.Close();
        }
    });

    private static MainWindowViewModel Menu() =>
        new(new MarcaDelNegocio(new ConfiguracionFalsa(), new TemaFalso(), NullLogger<MarcaDelNegocio>.Instance));
}
