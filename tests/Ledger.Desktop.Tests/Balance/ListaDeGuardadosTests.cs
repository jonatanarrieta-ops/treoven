using System.Windows;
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
        ElDelFoco().ShouldBe("Ver el balance del 1 al 30 de noviembre de 2026, $ 220.000");

        Presionar(Key.Escape);

        Lista(balance).IsOpen.ShouldBeFalse();
        Keyboard.FocusedElement.ShouldBeSameAs(boton);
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

        Presionar(Key.Escape);

        Lista(balance).IsOpen.ShouldBeFalse();
        Keyboard.FocusedElement.ShouldBeSameAs(boton);
    });

    private void ConDosGuardados(Action<PantallaDeBalance> prueba) => PantallaDeBalance.Abrir(
        aplicacion,
        Pequena,
        s => s.Guardados.AddRange(
        [
            BalanceFalso.Resumen(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)),
            BalanceFalso.Resumen(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 31), -120_000m),
        ]),
        prueba);

    private static Button AbrirLista(PantallaDeBalance balance)
    {
        var boton = balance.Con<Button>("Boton");
        boton.Focus().ShouldBeTrue();
        Pulsar();
        Lista(balance).IsOpen.ShouldBeTrue();
        return boton;
    }

    private static Popup Lista(PantallaDeBalance balance) => balance.Con<Popup>("Lista");

    private static string ElDelFoco() =>
        System.Windows.Automation.AutomationProperties.GetName(Keyboard.FocusedElement.ShouldBeAssignableTo<Button>()!);

    private static void Pulsar()
    {
        Teclado.Presionar(Key.Space);
        Teclado.Soltar(Key.Space);
        AplicacionDePrueba.Esperar();
    }
}
