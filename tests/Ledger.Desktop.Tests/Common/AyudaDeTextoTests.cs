using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using Ledger.Desktop.Common;
using Ledger.Desktop.Tests.Dobles;

namespace Ledger.Desktop.Tests.Common;

[Collection(nameof(AplicacionDePrueba))]
public sealed class AyudaDeTextoTests(AplicacionDePrueba aplicacion)
{
    [Theory]
    [InlineData("Termo", 300, true)]
    [InlineData("Chaqueta de cuero legítimo forrada", 80, true)]
    public void SoloSiSeCorta_ApagadaNoCambiaNada(string texto, double ancho, bool sale) =>
        SaleLaAyuda(texto, ancho, soloSiSeCorta: false).ShouldBe(sale);

    [Theory]
    [InlineData("Termo", 300, false)]
    [InlineData("Chaqueta de cuero legítimo forrada", 80, true)]
    public void SoloSiSeCorta_SaleSoloConElTextoRecortado(string texto, double ancho, bool sale) =>
        SaleLaAyuda(texto, ancho, soloSiSeCorta: true).ShouldBe(sale);

    // Al ensanchar la ventana el mismo texto ya cabe.
    [Fact]
    public void SoloSiSeCorta_SeMiraCadaVez() => aplicacion.Ejecutar(() =>
    {
        var texto = Crear("Chaqueta de cuero legítimo forrada", 80, soloSiSeCorta: true);
        var ventana = Mostrar(texto);
        try
        {
            Sale(texto).ShouldBeTrue();

            texto.Width = 400;
            AplicacionDePrueba.Esperar();

            Sale(texto).ShouldBeFalse();
        }
        finally
        {
            ventana.Close();
        }
    });

    // WPF pregunta con este evento antes de mostrar la ayuda, y no la muestra si alguien lo da por atendido.
    public static bool Sale(FrameworkElement elemento)
    {
        ArgumentNullException.ThrowIfNull(elemento);
        var pregunta = (ToolTipEventArgs)Activator.CreateInstance(
            typeof(ToolTipEventArgs), BindingFlags.Instance | BindingFlags.NonPublic, null, [true], null)!;
        elemento.RaiseEvent(pregunta);
        return elemento.ToolTip is not null && !pregunta.Handled;
    }

    private bool SaleLaAyuda(string contenido, double ancho, bool soloSiSeCorta)
    {
        bool sale = false;
        aplicacion.Ejecutar(() =>
        {
            var texto = Crear(contenido, ancho, soloSiSeCorta);
            var ventana = Mostrar(texto);
            sale = Sale(texto);
            ventana.Close();
        });
        return sale;
    }

    private static TextBlock Crear(string texto, double ancho, bool soloSiSeCorta)
    {
        var bloque = new TextBlock { Text = texto, ToolTip = texto, Width = ancho, TextTrimming = TextTrimming.CharacterEllipsis };
        AyudaDeTexto.SetSoloSiSeCorta(bloque, soloSiSeCorta);
        return bloque;
    }

    private static Window Mostrar(TextBlock texto)
    {
        var ventana = new Window { Content = texto, Width = 500, Height = 100 };
        AplicacionDePrueba.Mostrar(ventana);
        return ventana;
    }
}
