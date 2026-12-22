using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Ledger.Application.Balance;
using Ledger.Desktop.Common;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Domain.Common;
using static Ledger.Desktop.Tests.Balance.PantallaDeBalance;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;

namespace Ledger.Desktop.Tests.Balance;

[Collection(nameof(AplicacionDePrueba))]
public sealed class BalancePageTests(AplicacionDePrueba aplicacion)
{
    private static readonly string[] Lecturas =
    [
        "Ventas: $ 1.000.000", "Comisiones: −$ 50.000", "Costo de lo vendido: −$ 300.000", "Ganancia sin gastos: $ 650.000",
        "Gastos fijos: −$ 400.000", "Gastos variables: −$ 30.000", "Le quedaron: $ 220.000",
        "22 de 100 puntos", "Diciembre: $ 220.000", "Noviembre completo: $ 200.000",
        "Libretas: $ 1.000.000", "Efectivo: $ 800.000", "Tienda física: $ 750.000, 75 %", "WhatsApp: $ 250.000, 25 %",
    ];

    public static TheoryData<double, double> Tamanos => new()
    {
        { Pequena.Width, Pequena.Height },
        { Mediana.Width, Mediana.Height },
    };

    // Volver a leer trae lo mismo: con el envoltorio de WPF, el lector se quedaría con lo que ya no está.
    [Fact]
    public void DespuesDeVolverALeer_LosLectoresVenCadaBarraUnaSolaVez() => Abrir(aplicacion, new Size(1018, 1500), _ => { }, balance =>
    {
        LectorDePantalla.Leer(balance.Ventana, "Contenido").ShouldNotBeEmpty();
        balance.ViewModel.CargarAsync().IsCompletedSuccessfully.ShouldBeTrue();
        AplicacionDePrueba.Esperar();

        var leido = LectorDePantalla.Leer(balance.Ventana, "Contenido").Where(e => e.SeVe).Select(e => e.Nombre).ToList();
        leido.Where(Lecturas.Contains).ShouldBe(Lecturas);
        leido.ShouldContain("De cada $ 100 que vendió, ganó $ 22");
        leido.ShouldContain("Jueves 3 de diciembre: $ 1.000.000");
        leido.Count(n => n.Contains("de diciembre: $", StringComparison.Ordinal)).ShouldBe(31);
        leido.ShouldContain("Lo que tiene hoy");
        leido.ShouldAllBe(n => !n.Contains('{'));
    });

    [Theory]
    [MemberData(nameof(Tamanos))]
    public void ConCifrasGrandes_NingunaSaleCortada(double ancho, double alto) =>
        Abrir(aplicacion, new Size(ancho, alto), ConCifrasGrandes, balance =>
        {
            var contenido = balance.Con<ScrollViewer>("Contenido");
            contenido.ScrollableWidth.ShouldBe(0);
            var montos = Descendientes<TextBlock>(contenido).Where(t => t.IsVisible && t.Text.Contains("$ ", StringComparison.Ordinal)).ToList();

            montos.Count.ShouldBeGreaterThanOrEqualTo(18);
            montos.ShouldContain(t => t.Text == "−$ 12.500.000");
            foreach (var monto in montos.Where(t => t.TextWrapping == TextWrapping.NoWrap))
            {
                TextosDibujados.EstaCompleto(contenido, monto);
            }
        });

    [Theory]
    [InlineData(818, false)]
    [InlineData(1018, true)]
    public void LosTresPaneles_EnLaVentanaPequenaQuedanEnDosColumnas(double ancho, bool alLado) =>
        Abrir(aplicacion, new Size(ancho, 662), _ => { }, balance =>
        {
            var pagina = balance.Con<ScrollViewer>("Contenido");
            var (vendido, pagado, canales) = (Rectangulo("Vendido"), Rectangulo("Pagado"), Rectangulo("PorCanal"));

            pagado.Top.ShouldBe(vendido.Top);
            pagado.Left.ShouldBeGreaterThan(vendido.Right);
            (canales.Top == vendido.Top).ShouldBe(alLado);
            if (!alLado)
            {
                canales.Top.ShouldBeGreaterThan(vendido.Bottom);
                canales.Left.ShouldBe(vendido.Left);
                canales.Right.ShouldBe(pagado.Right, 0.01);
            }

            Rect Rectangulo(string nombre)
            {
                var panel = balance.Con<Border>(nombre);
                return new Rect(panel.TranslatePoint(default, pagina), panel.RenderSize);
            }
        });

    // Treinta y un días en la ventana pequeña: el número es más ancho que su barra.
    [Fact]
    public void LosDiasDelMes_SeLeenEnterosAunqueLaBarraSeaAngosta() => Abrir(aplicacion, Pequena, _ => { }, balance =>
    {
        var grafico = balance.Con<GraficoDeBarras>("PorDia");
        var dias = Descendientes<TextBlock>(grafico).Where(t => t.Text.Length > 0).ToList();

        dias.Select(d => d.Text).ShouldBe(["1", "5", "10", "15", "20", "25", "30"]);
        dias.ShouldAllBe(d => LayoutInformation.GetLayoutClip(d) == null);
    });

    [Fact]
    public void ConPerdida_LoDiceConPalabrasYSigno() => Abrir(
        aplicacion,
        Mediana,
        s =>
        {
            s.Indicadores = BalanceFalso.ConGanancia with { GastosFijos = Money.De(740_000m) };
            s.AnteriorTieneDatos = false;
        },
        balance =>
        {
            var textos = balance.Textos("Cascada").ToList();
            textos.Count(t => t == "Pérdida").ShouldBe(2);
            textos.Count(t => t == "−$ 120.000").ShouldBe(2);
            textos.ShouldNotContain("Diciembre");
            balance.Con<FrameworkElement>("Comparacion").IsVisible.ShouldBeFalse();
        });

    [Fact]
    public void SinVentas_LoDiceEnVezDeDibujar() => Abrir(aplicacion, Mediana, s => s.Vaciar(), balance =>
    {
        balance.Con<FrameworkElement>("CadaCien").IsVisible.ShouldBeFalse();
        balance.Con<GraficoDeBarras>("PorDia").IsVisible.ShouldBeFalse();
        balance.Textos("Contenido").Count(t => t == "No hay ventas en este periodo.").ShouldBe(3);
        balance.Textos("Contenido").ShouldContain("No recibió dinero en este periodo.");
    });

    [Fact]
    public void ConElTeclado_SeLlegaAlFinalDeLaPagina() => Abrir(aplicacion, Pequena, _ => { }, balance =>
    {
        var contenido = balance.Con<ScrollViewer>("Contenido");
        contenido.ScrollableHeight.ShouldBeGreaterThan(0);
        contenido.Focus().ShouldBeTrue();

        for (int i = 0; i < 4; i++)
        {
            Presionar(Key.PageDown);
        }

        contenido.VerticalOffset.ShouldBe(contenido.ScrollableHeight);
    });

    // Sin ventas no hay barras que reciban el foco: es la única forma de bajar sin el ratón.
    [Fact]
    public void Tab_DespuesDeGuardar_LlegaALaZonaQueSeDesliza() => Abrir(aplicacion, Pequena, s => s.Vaciar(), balance =>
    {
        balance.Con<Button>("Guardar").Focus().ShouldBeTrue();

        Presionar(Key.Tab);

        Keyboard.FocusedElement.ShouldBeSameAs(balance.Con<ScrollViewer>("Contenido"));
    });

    // El marco del foco mide lo que la zona que se desliza: pegado a los paneles, les taparía el borde.
    [Fact]
    public void ElMarcoDelFoco_NoTapaLosPaneles_YEllosSiguenAlineadosConElTitulo() => Abrir(aplicacion, Mediana, _ => { }, balance =>
    {
        var contenido = balance.Con<ScrollViewer>("Contenido");
        var primero = Descendientes<Border>(balance.Con<FrameworkElement>("Cascada")).First(b => b.BorderThickness.Left > 0);
        var encabezado = balance.Con<FrameworkElement>("Encabezado");

        var esquina = primero.TranslatePoint(default, contenido);
        esquina.X.ShouldBeGreaterThanOrEqualTo(4);
        esquina.Y.ShouldBeGreaterThanOrEqualTo(4);
        primero.TranslatePoint(default, balance.Ventana).X.ShouldBe(encabezado.TranslatePoint(default, balance.Ventana).X, 0.01);
    });

    // El botón se apaga al guardar: sin otro sitio, el teclado se quedaría sin dónde seguir.
    [Fact]
    public void Guardar_ConElTeclado_DejaElFocoEnGuardados() => Abrir(aplicacion, Mediana, _ => { }, balance =>
    {
        balance.Con<Button>("Guardar").Focus().ShouldBeTrue();

        Teclado.Presionar(Key.Space);
        Teclado.Soltar(Key.Space);
        AplicacionDePrueba.Esperar();

        balance.ViewModel.YaGuardado.ShouldBeTrue();
        Keyboard.FocusedElement.ShouldBeSameAs(balance.Con<Button>("Boton"));
    });

    private static void ConCifrasGrandes(BalanceFalso servicio)
    {
        var doce = Money.De(12_500_000m);
        servicio.Indicadores = new(doce, doce, doce, doce, doce, doce, doce, doce, 12_345, doce, Money.De(125_000_000m));
        servicio.UtilidadAnterior = -12_500_000m;
        servicio.Pagos = [new("Transferencia Bancolombia ahorros", 12_500_000m)];
        servicio.Canales = [new("Por WhatsApp, Instagram y Facebook", 12_500_000m)];
        servicio.Categorias = [new("Camisetas estampadas de manga larga", 12_500_000m)];
    }
}
