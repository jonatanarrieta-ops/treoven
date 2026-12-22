using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Ledger.Desktop.Tests.Dobles;
using static Ledger.Desktop.Tests.Balance.PantallaDeBalance;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;
using Button = System.Windows.Controls.Button;

namespace Ledger.Desktop.Tests.Balance;

[Collection(nameof(AplicacionDePrueba))]
public sealed class ListaDeGuardadosTests(AplicacionDePrueba aplicacion)
{
    [Fact]
    public void Abrir_LlevaElFocoALaLista_YEscLaCierraYLoDevuelve() => ConDosGuardados(balance =>
    {
        var boton = AbrirLista(balance);
        ElDelFoco().ShouldBe("Ver el balance del 1 al 30 de noviembre de 2026, ganancia cuando lo guardó: $ 220.000");

        Presionar(Key.Escape);

        Lista(balance).IsOpen.ShouldBeFalse();
        Keyboard.FocusedElement.ShouldBeSameAs(boton);
    });

    // "Ver" calcula otra vez el periodo: si algo se corrigió después de guardar, su ganancia es otra.
    [Fact]
    public void LaLista_DiceQueLaGananciaEsLaDeCuandoSeGuardo() => ConDosGuardados(balance =>
    {
        AbrirLista(balance);

        var nota = Descendientes<TextBlock>(Lista(balance).Child).Where(t => t.IsVisible && t.Text.StartsWith("Ganancia cuando", StringComparison.Ordinal))
            .ShouldHaveSingleItem();
        nota.Text.ShouldBe("Ganancia cuando lo guardó. «Ver» la calcula otra vez.");
    });

    // Tab no se sale de la lista mientras está abierta: detrás no se ve a dónde fue.
    [Fact]
    public void Tab_RecorreCadaBotonYVuelveAlPrimero() => ConDosGuardados(balance =>
    {
        AbrirLista(balance);
        var recorrido = new List<string>();
        for (int i = 0; i < 5; i++)
        {
            recorrido.Add(ElDelFoco());
            Presionar(Key.Tab);
        }

        recorrido.Select(r => r[..r.IndexOf(' ', StringComparison.Ordinal)]).ShouldBe(["Ver", "Eliminar", "Ver", "Eliminar", "Ver"]);
        recorrido[1].ShouldBe("Eliminar el balance guardado del 1 al 30 de noviembre de 2026");
        recorrido[4].ShouldBe(recorrido[0]);
    });

    [Fact]
    public void Ver_MuestraEsePeriodoYDevuelveElFoco() => ConDosGuardados(balance =>
    {
        var boton = AbrirLista(balance);

        Pulsar();

        Lista(balance).IsOpen.ShouldBeFalse();
        Keyboard.FocusedElement.ShouldBeSameAs(boton);
        balance.ViewModel.TextoPeriodo.ShouldBe("Del 1 al 30 de noviembre de 2026");
    });

    // Al cerrarse la pregunta, el foco vuelve a donde estaba al abrirla: tiene que ser un sitio que siga existiendo.
    [Fact]
    public void Eliminar_PreguntaConLaListaCerradaYElFocoEnElBoton() => ConDosGuardados(balance =>
    {
        var boton = AbrirLista(balance);
        Presionar(Key.Tab);
        bool? abierta = null;
        IInputElement? conElFoco = null;
        balance.Dialogos.AlPreguntar = () => (abierta, conElFoco) = (Lista(balance).IsOpen, Keyboard.FocusedElement);

        Pulsar();

        abierta.ShouldBe(false);
        conElFoco.ShouldBeSameAs(boton);
        balance.Con<Button>("Boton").Content.ShouldBe("Guardados (1)");
    });

    [Fact]
    public void SinGuardados_LoDiceYEscTambienCierra() => PantallaDeBalance.Abrir(aplicacion, Pequena, _ => { }, balance =>
    {
        var boton = AbrirLista(balance);
        Descendientes<TextBlock>(Lista(balance).Child).ShouldContain(t => t.IsVisible && t.Text.StartsWith("Todavía no", StringComparison.Ordinal));
        Descendientes<TextBlock>(Lista(balance).Child).ShouldNotContain(t => t.IsVisible && t.Text.StartsWith("Ganancia", StringComparison.Ordinal));

        Presionar(Key.Escape);

        Lista(balance).IsOpen.ShouldBeFalse();
        Keyboard.FocusedElement.ShouldBeSameAs(boton);
    });

    // Las flechas y el riel de la barra también son botones, pero no eligen nada.
    [Fact]
    public void DeslizarConLaBarra_DejaElFocoEnLaLista_YEscLaCierra() => ConOnceGuardados(balance =>
    {
        var boton = AbrirLista(balance);
        var contenido = Lista(balance).Child;
        var barra = Descendientes<ScrollBar>(contenido).Single(b => b.IsVisible && b.Orientation == Orientation.Vertical);

        var bajar = Descendientes<RepeatButton>(barra).Last(b => b.IsVisible && b.ActualHeight > 0);
        ((IInvokeProvider)UIElementAutomationPeer.CreatePeerForElement(bajar).GetPattern(PatternInterface.Invoke)).Invoke();
        AplicacionDePrueba.Esperar();

        barra.Value.ShouldBeGreaterThan(0);
        Lista(balance).IsOpen.ShouldBeTrue();
        contenido.IsKeyboardFocusWithin.ShouldBeTrue();

        Presionar(Key.Escape);

        Lista(balance).IsOpen.ShouldBeFalse();
        Keyboard.FocusedElement.ShouldBeSameAs(boton);
    });

    [Fact]
    public void Esc_ConElFocoFueraDeLaLista_TambienLaCierra() => ConDosGuardados(balance =>
    {
        var boton = AbrirLista(balance);
        balance.Con<ScrollViewer>("Contenido").Focus().ShouldBeTrue();

        Presionar(Key.Escape);

        Lista(balance).IsOpen.ShouldBeFalse();
        Keyboard.FocusedElement.ShouldBeSameAs(boton);
    });

    // Un clic fuera de la lista la cierra y después sigue su camino: si llegara al botón, la volvería a abrir.
    [Fact]
    public void ElClicQueCierraLaLista_NoLeLlegaAlBoton_YElSiguienteSi() => ConDosGuardados(balance =>
    {
        var lista = Lista(balance);
        lista.StaysOpen.ShouldBeFalse("Un clic fuera de la lista tiene que cerrarla.");
        RecibeClics(balance).ShouldBeTrue();
        AbrirLista(balance);
        bool? alCerrarse = null;
        lista.Closed += (_, _) => alCerrarse = RecibeClics(balance);

        lista.IsOpen = false;

        RecibeClics(balance).ShouldBeFalse();
        AplicacionDePrueba.Esperar();
        alCerrarse.ShouldBe(false);
        RecibeClics(balance).ShouldBeTrue();
        lista.IsOpen.ShouldBeFalse();
    });

    private void ConOnceGuardados(Action<PantallaDeBalance> prueba) => PantallaDeBalance.Abrir(
        aplicacion,
        Pequena,
        s => s.Guardados.AddRange(Enumerable.Range(1, 11)
            .Select(mes => new DateOnly(2026, mes, 1))
            .Select(inicio => BalanceFalso.Resumen(inicio, inicio.AddMonths(1).AddDays(-1)))),
        prueba);

    private void ConDosGuardados(Action<PantallaDeBalance> prueba) => PantallaDeBalance.Abrir(
        aplicacion,
        Pequena,
        s => s.Guardados.AddRange(
        [
            BalanceFalso.Resumen(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)),
            BalanceFalso.Resumen(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 31), -120_000m),
        ]),
        prueba);

    // Windows cierra una lista así cuando otro programa pasa al frente, también a mitad de una prueba. Aquí solo la cierra
    // la página.
    private static Button AbrirLista(PantallaDeBalance balance)
    {
        Lista(balance).StaysOpen = true;
        var boton = balance.Con<Button>("Boton");
        boton.Focus().ShouldBeTrue();
        Pulsar();
        Lista(balance).IsOpen.ShouldBeTrue();
        return boton;
    }

    private static Popup Lista(PantallaDeBalance balance) => balance.Con<Popup>("Lista");

    // Pregunta a la página qué hay en el centro del botón: el ratón de verdad y las ventanas de encima no cuentan.
    private static bool RecibeClics(PantallaDeBalance balance)
    {
        var boton = balance.Con<Button>("Boton");
        var centro = boton.TranslatePoint(new Point(boton.ActualWidth / 2, boton.ActualHeight / 2), balance.Ventana);
        return balance.Ventana.InputHitTest(centro) is DependencyObject tocado && (tocado == boton || boton.IsAncestorOf(tocado));
    }

    private static string ElDelFoco() =>
        System.Windows.Automation.AutomationProperties.GetName(Keyboard.FocusedElement.ShouldBeAssignableTo<Button>()!);

    private static void Pulsar()
    {
        Teclado.Presionar(Key.Space);
        Teclado.Soltar(Key.Space);
        AplicacionDePrueba.Esperar();
    }
}
