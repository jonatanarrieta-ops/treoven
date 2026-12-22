using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Ledger.Desktop.Caja;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Tests.Gastos;
using Ledger.Desktop.Tests.Tema;
using static Ledger.Desktop.Tests.Caja.CajaDePrueba;
using static Ledger.Desktop.Tests.Caja.PantallaDeCaja;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;
using static Ledger.Desktop.Tests.Dobles.TextosDibujados;

namespace Ledger.Desktop.Tests.Caja;

[Collection(nameof(AplicacionDePrueba))]
public sealed class VentanaCerrarCajaTests(AplicacionDePrueba aplicacion)
{
    private const decimal Millones = 12_500_000m;

    private static readonly Size Pequena = new(900, 600);

    private readonly DialogosFalsos _dialogos = new();

    // Con lo que más ocupa a la vez: la nota, el aviso más largo de la plata que entró después, un error y millones por todas partes.
    [Theory]
    [InlineData(900, 600, 876, 552)]
    [InlineData(1100, 700, 1010, 618)]
    [InlineData(1920, 1040, 1010, 618)]
    public void CabeEntera(double anchoDelPrograma, double altoDelPrograma, double ancho, double alto) => ConLaVentana(
        (ventana, cierre, _) =>
        {
            cierre.Mostrar(Dia(21, Millones), SinCerrar() with { EfectivoDespues = Millones });
            cierre.Billetes[0].Cantidad = "125";
            cierre.Billetes[1].Cantidad = "99999";
            cierre.Billetes[2].Cantidad = "1234";
            cierre.Monedas[0].Cantidad = "99999";
            cierre.CerrarCommand.Execute(null);
            AplicacionDePrueba.Esperar();

            ventana.ActualWidth.ShouldBe(ancho, 1);
            ventana.ActualHeight.ShouldBe(alto, 1);
            cierre.Aviso.Mensaje.ShouldBe("No cuadra: escriba qué pasó.");
            var visibles = Descendientes<FrameworkElement>(ventana)
                .Where(e => e.IsVisible && e is TextBlock or TextBox or Button).ToList();
            visibles.Count.ShouldBeGreaterThan(50);
            visibles.ShouldAllBe(e => EstaDentro(e, ventana));
            EstanCompletos(ventana, "¿Cuánto hay en el cajón?", "Lunes 21 de diciembre", "¿Qué pasó?");
            Descendientes<TextBlock>(ventana).Where(t => t.IsVisible && t.Text.StartsWith("$ ", StringComparison.Ordinal)).ToList()
                .ForEach(t => EstaCompleto(ventana, t));
            EstanCompletos(
                ventana, "Después de ese día entraron $\u00a012.500.000 en efectivo. No los cuente: no son de esta caja.");
            Casillas(ventana).ShouldAllBe(c => SinCortar(c));
            NadaSeMonta(Con<Panel>(ventana, "Cuenta"));
        },
        new Size(anchoDelPrograma, altoDelPrograma));

    [Theory]
    [InlineData(900, 600)]
    [InlineData(1100, 700)]
    public void Tab_RecorreLasCasillasDeMayorAMenor(double ancho, double alto) => ConLaVentana(
        (ventana, cierre, _) =>
        {
            foreach (var esperada in cierre.Billetes.Concat(cierre.Monedas))
            {
                var casilla = Keyboard.FocusedElement.ShouldBeOfType<TextBox>();
                casilla.DataContext.ShouldBe(esperada);
                AutomationProperties.GetName(casilla).ShouldBe(esperada.Nombre);
                Presionar(Key.Tab);
            }

            Con<Button>(ventana, "Cerrar").IsKeyboardFocused.ShouldBeTrue();
            cierre.Billetes[1].Nombre.ShouldBe("Billetes de $\u00a050.000");
            cierre.Monedas[1].Nombre.ShouldBe("Monedas de $\u00a0500");
        },
        new Size(ancho, alto));

    [Fact]
    public void LasFlechas_SumanYRestan() => ConLaVentana((_, cierre, _) =>
    {
        Presionar(Key.Up);
        Presionar(Key.Up);
        Presionar(Key.Up);
        Presionar(Key.Down);
        cierre.Billetes[0].Cantidad.ShouldBe("2");

        // Queda seleccionado: el número que se escriba lo reemplaza.
        ((TextBox)Keyboard.FocusedElement).SelectedText.ShouldBe("2");
        Presionar(Key.Tab);
        Presionar(Key.Down);
        cierre.Billetes[1].Cantidad.ShouldBeEmpty();
    });

    // Quien cuenta escribe y da Enter: no puede quedar cerrada a medio contar.
    [Fact]
    public void Enter_PasaALaSiguienteSinCerrar() => ConLaVentana((ventana, cierre, servicio) =>
    {
        ((TextBox)Keyboard.FocusedElement).Text = "4";
        cierre.Billetes[1].Cantidad = "7";
        Presionar(Key.Enter);

        var segunda = Keyboard.FocusedElement.ShouldBeOfType<TextBox>();
        (segunda.DataContext, segunda.SelectedText).ShouldBe((cierre.Billetes[1], "7"));

        Casillas(ventana)[^1].Focus();
        Presionar(Key.Enter);
        Con<TextBox>(ventana, "Nota").IsKeyboardFocused.ShouldBeTrue();
        Presionar(Key.Enter);
        Con<Button>(ventana, "Cerrar").IsKeyboardFocused.ShouldBeTrue();
        servicio.Cierres.ShouldBeEmpty();
    });

    // Un código de barras leído en una casilla: cabe lo justo para ver que no es una cantidad, y no pasa por una.
    [Theory]
    [InlineData("7701234567890")]
    [InlineData("012345678905")]
    public void LoQueNoCabeEnUnaCantidad_SeVeEnteroYNoSeEntiende(string leido) => ConLaVentana((ventana, cierre, _) =>
    {
        var casilla = Casillas(ventana)[0];
        Escribir(casilla, leido);
        AplicacionDePrueba.Esperar();

        (casilla.Text, cierre.Billetes[0].SeEntiende).ShouldBe((leido[..6], false));
        SinCortar(casilla).ShouldBeTrue();
    });

    // Como en la maqueta: al hacer clic en el 3 y escribir 5 queda 5. El segundo clic ya pone el cursor.
    [Fact]
    public void ClicEnUnaCasilla_SeleccionaLoQueTiene() => ConLaVentana((ventana, cierre, _) =>
    {
        cierre.Billetes[1].Cantidad = "3";
        var casilla = Casillas(ventana)[1];

        Pulsar(casilla).ShouldBeTrue();
        (casilla.IsKeyboardFocused, casilla.SelectedText).ShouldBe((true, "3"));
        Escribir(casilla, "5");
        cierre.Billetes[1].Cantidad.ShouldBe("5");

        Pulsar(casilla).ShouldBeFalse();
    });

    [Fact]
    public void LosBotones_SumanYRestanSinSerParadasDeTab() => ConLaVentana((ventana, cierre, _) =>
    {
        var botones = Descendientes<Button>(Con<CajonDeEfectivo>(ventana, "Cajon")).ToList();
        botones.Count.ShouldBe(22);
        botones.ShouldAllBe(b => !b.Focusable);
        botones.Take(2).Select(AutomationProperties.GetName).ShouldBe(["Quitar un billete de $\u00a0100.000", "Poner un billete de $\u00a0100.000"]);
        AutomationProperties.GetName(botones[^1]).ShouldBe("Poner una moneda de $\u00a050");

        botones[1].Command.Execute(null);
        botones[1].Command.Execute(null);
        botones[0].Command.Execute(null);
        cierre.Billetes[0].Cantidad.ShouldBe("1");
    });

    [Fact]
    public void Esc_SinContar_CierraSinPreguntar() => ConLaVentana((ventana, cierre, servicio) =>
    {
        Presionar(Key.Escape);

        (ventana.IsVisible, cierre.SeCerro, _dialogos.Preguntas).ShouldBe((false, false, 0));
        servicio.Cierres.ShouldBeEmpty();
    });

    [Fact]
    public void CerrarLaVentanaConAlgoContado_Pregunta() => ConLaVentana((ventana, cierre, _) =>
    {
        cierre.Billetes[0].Cantidad = "4";
        _dialogos.Confirmar = false;
        Presionar(Key.Escape);
        (ventana.IsVisible, _dialogos.Preguntas).ShouldBe((true, 1));
        _dialogos.UltimoMensaje.ShouldBe("¿Salir sin cerrar la caja? Lo que contó no se guardará.");

        _dialogos.Confirmar = true;
        Presionar(Key.Escape);
        ventana.IsVisible.ShouldBeFalse();
    });

    [Fact]
    public void AlCerrarLaCaja_LaVentanaSeVaSinPreguntar() => ConLaVentana((ventana, cierre, servicio) =>
    {
        var espera = new TaskCompletionSource();
        servicio.Espera = espera.Task;
        (cierre.Billetes[0].Cantidad, cierre.Billetes[2].Cantidad, cierre.Billetes[3].Cantidad) = ("4", "1", "1");
        Con<Button>(ventana, "Cerrar").Focus();
        Presionar(Key.Enter);

        ventana.Close();
        AplicacionDePrueba.Esperar();
        ventana.IsVisible.ShouldBeTrue();

        espera.SetResult();
        AplicacionDePrueba.Esperar();
        (ventana.IsVisible, cierre.SeCerro, _dialogos.Preguntas).ShouldBe((false, true, 0));
    });

    [Fact]
    public void ElCursorVaALoQueHayQueCorregir() => ConLaVentana((ventana, cierre, _) =>
    {
        var cerrar = Con<Button>(ventana, "Cerrar");
        cerrar.Focus();
        Presionar(Key.Enter);
        ((TextBox)Keyboard.FocusedElement).DataContext.ShouldBe(cierre.Billetes[0]);

        cierre.Monedas[2].Cantidad = "tres";
        cerrar.Focus();
        Presionar(Key.Enter);
        var casilla = Keyboard.FocusedElement.ShouldBeOfType<TextBox>();
        (casilla.DataContext, casilla.SelectedText).ShouldBe((cierre.Monedas[2], "tres"));

        cierre.Monedas[2].Cantidad = "3";
        cerrar.Focus();
        Presionar(Key.Enter);
        Con<TextBox>(ventana, "Nota").IsKeyboardFocused.ShouldBeTrue();
    });

    [Fact]
    public void SoloElTotal_CambiaElCajonPorUnCampo() => ConLaVentana((ventana, cierre, _) =>
    {
        cierre.Billetes[0].Cantidad = "125";
        Con<RadioButton>(ventana, "SoloTotal").IsChecked = true;
        AplicacionDePrueba.Esperar();

        Con<CajonDeEfectivo>(ventana, "Cajon").IsVisible.ShouldBeFalse();
        var total = Con<TextBox>(ventana, "Total");
        (total.IsVisible, total.Text).ShouldBe((true, "12.500.000"));
        EstanCompletos(ventana, "Escriba el total", "Sobran", "$ 12.070.000");

        Con<RadioButton>(ventana, "Contar").IsChecked = true;
        AplicacionDePrueba.Esperar();
        Casillas(ventana)[0].Text.ShouldBe("125");
    });

    [Fact]
    public void ElBotonDeCerrar_DiceElResultado() => ConLaVentana((ventana, cierre, _) =>
    {
        cierre.Billetes[0].Cantidad = "4";
        AplicacionDePrueba.Esperar();

        AutomationProperties.GetHelpText(Con<Button>(ventana, "Cerrar")).ShouldBe("Faltan $ 30.000");
    });

    // La denominación se lee sobre su billete o moneda, contada o sin contar.
    [Theory]
    [InlineData("")]
    [InlineData("3")]
    public void CadaDenominacion_SeLeeSobreSuColor(string cantidad) => ConLaVentana((ventana, cierre, _) =>
    {
        var casillas = cierre.Billetes.Concat(cierre.Monedas).ToList();
        casillas.ForEach(c => c.Cantidad = cantidad);
        AplicacionDePrueba.Esperar();
        var hueco = ((SolidColorBrush)ventana.FindResource("BrochaHuecoDelCajon")).Color;

        var rotulos = Descendientes<TextBlock>(Con<CajonDeEfectivo>(ventana, "Cajon")).Where(t => t.Name == "Rotulo").ToList();
        rotulos.Select(r => r.Text).ShouldBe(casillas.Select(c => c.Rotulo));
        foreach (var rotulo in rotulos)
        {
            var papel = Descendientes<Border>(VisualTreeHelper.GetParent(rotulo)).Single(b => b.Name == "Papel");
            double opacidad = ((UIElement)VisualTreeHelper.GetParent(papel)).Opacity;
            opacidad.ShouldBe(cantidad.Length == 0 ? 0.45 : 1);
            var fondo = Mezclar(((SolidColorBrush)papel.Background).Color, hueco, opacidad);

            PaletasTests.Contraste(((SolidColorBrush)rotulo.Foreground).Color, fondo).ShouldBeGreaterThanOrEqualTo(4.5, rotulo.Text);
        }
    });

    private static Color Mezclar(Color encima, Color debajo, double opacidad)
    {
        byte Canal(byte a, byte b) => (byte)Math.Round((a * opacidad) + (b * (1 - opacidad)));
        return Color.FromRgb(Canal(encima.R, debajo.R), Canal(encima.G, debajo.G), Canal(encima.B, debajo.B));
    }

    private static List<TextBox> Casillas(DependencyObject raiz) =>
        [.. Descendientes<TextBox>(Con<CajonDeEfectivo>(raiz, "Cajon"))];

    private static void Escribir(TextBox casilla, string texto)
    {
        casilla.Focus();
        TextCompositionManager.StartComposition(new TextComposition(InputManager.Current, casilla, texto));
    }

    // Verdadero si el clic no llega al campo, que pondría el cursor donde está el ratón.
    private static bool Pulsar(TextBox casilla)
    {
        var clic = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = Mouse.PreviewMouseDownEvent };
        casilla.RaiseEvent(clic);
        return clic.Handled;
    }

    private static bool SinCortar(TextBox casilla)
    {
        var zona = Descendientes<ScrollViewer>(casilla).First();
        return zona.ExtentWidth <= zona.ViewportWidth;
    }

    private static bool EstaDentro(FrameworkElement elemento, Window ventana)
    {
        var lugar = elemento.TransformToAncestor(ventana).TransformBounds(new Rect(elemento.RenderSize));
        return new Rect(-0.5, -0.5, ventana.ActualWidth + 1, ventana.ActualHeight + 1).Contains(lugar);
    }

    // Lo de arriba no pisa lo que va pegado abajo.
    private static void NadaSeMonta(Panel cuenta)
    {
        var lugares = cuenta.Children.OfType<FrameworkElement>().Where(e => e.IsVisible)
            .Select(e => e.TransformToAncestor(cuenta).TransformBounds(new Rect(e.RenderSize)))
            .OrderBy(r => r.Top).ToList();
        lugares.Count.ShouldBe(2);
        lugares[0].Bottom.ShouldBeLessThanOrEqualTo(lugares[1].Top);
        Descendientes<FrameworkElement>(cuenta).Where(e => e.IsVisible && e.Name is "Nota")
            .Single().TranslatePoint(new Point(0, 62), cuenta).Y.ShouldBeLessThanOrEqualTo(lugares[1].Top);
    }

    private void ConLaVentana(Action<VentanaCerrarCaja, CerrarCajaViewModel, CajaFalsa> prueba, Size? programa = null) =>
        aplicacion.Ejecutar(() =>
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
            var servicio = new CajaFalsa { Estado = Abierta() };
            var cierre = new CerrarCajaViewModel(
                servicio, new RelojDeGastos { Ahora = new(2026, 12, 22, 19, 0, 0, TimeSpan.FromHours(-5)) });
            cierre.Mostrar(servicio.Estado.DeHoy!, servicio.Estado);
            var ventana = new VentanaCerrarCaja(cierre, _dialogos);
            ventana.AjustarA(programa ?? Pequena);
            AplicacionDePrueba.Mostrar(ventana);
            try
            {
                prueba(ventana, cierre, servicio);
            }
            finally
            {
                _dialogos.Confirmar = true;
                ventana.Close();
                AplicacionDePrueba.Esperar();
            }
        });
}
