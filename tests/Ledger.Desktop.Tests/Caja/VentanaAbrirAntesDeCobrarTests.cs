using System.Globalization;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using Ledger.Application.Caja;
using Ledger.Desktop.Caja;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Domain.Caja;
using Ledger.Domain.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using static Ledger.Desktop.Tests.Caja.CajaDePrueba;
using static Ledger.Desktop.Tests.Caja.PantallaDeCaja;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;
using static Ledger.Desktop.Tests.Dobles.TextosDibujados;

namespace Ledger.Desktop.Tests.Caja;

[Collection(nameof(AplicacionDePrueba))]
public sealed class VentanaAbrirAntesDeCobrarTests(AplicacionDePrueba aplicacion)
{
    [Fact]
    public void AlAbrirse_LoQueSeEscribaReemplazaLaBasePropuesta_YEnterAbreYCobra() => ConLaVentana((ventana, pregunta, servicio) =>
    {
        var campo = Con<TextBox>(ventana, "Base");
        (campo.IsKeyboardFocused, campo.SelectedText).ShouldBe((true, "100.000"));
        UIElementAutomationPeer.CreatePeerForElement(campo).GetName().ShouldBe("Plata para empezar");

        campo.SelectedText = "80000";
        AplicacionDePrueba.Esperar();
        Presionar(Key.Enter);

        servicio.Abiertas.ShouldBe([80_000m]);
        (pregunta.Decision, ventana.IsVisible).ShouldBe((AntesDeCobrar.Cobrar, false));
    });

    [Fact]
    public void Esc_CancelaElCobro() => ConLaVentana((ventana, pregunta, servicio) =>
    {
        Presionar(Key.Escape);

        (pregunta.Decision, ventana.IsVisible).ShouldBe((AntesDeCobrar.Cancelar, false));
        servicio.Abiertas.ShouldBeEmpty();
    });

    // Falla algo cuando la ventana ya se cerró: vale lo que la persona respondió, y si no respondió nada se cobra.
    [Theory]
    [InlineData(Key.Escape, AntesDeCobrar.Cancelar)]
    [InlineData(Key.Enter, AntesDeCobrar.Cobrar)]
    [InlineData(null, AntesDeCobrar.Cobrar)]
    public void SiFallaDespuesDeMostrarla_ValeLoQueSeRespondio(Key? tecla, AntesDeCobrar esperada) => aplicacion.Ejecutar(() =>
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var registro = new RegistroFalso<AbrirAntesDeCobrarViewModel>();
        var falla = new InvalidOperationException("se cayó la pantalla");
        var pregunta = new AbrirAntesDeCobrarViewModel(new CajaFalsa { Estado = SinAbrir() }, registro);
        var ventana = new VentanaAbrirAntesDeCobrar(pregunta);
        try
        {
            var decision = pregunta.PreguntarAsync(() => Task.FromResult(true), () =>
            {
                AplicacionDePrueba.Mostrar(ventana);
                if (tecla is Key presionada)
                {
                    Presionar(presionada);
                }

                throw falla;
            });

            decision.IsCompletedSuccessfully.ShouldBeTrue();
            decision.GetAwaiter().GetResult().ShouldBe(esperada);
            registro.Errores.ShouldBe([falla]);
        }
        finally
        {
            ventana.Close();
        }
    });

    // El Enter con el que se cobró todavía está abajo cuando aparece la pregunta.
    [Fact]
    public void ElEnterQueSigueSostenido_NoResponde() => ConLaVentana((ventana, pregunta, servicio) =>
    {
        Con<Button>(ventana, "Abrir").Focus().ShouldBeTrue();
        KeyEventHandler deLaOtraVentana = (_, e) => e.Handled = true;
        ventana.PreviewKeyDown += deLaOtraVentana;
        Teclado.Sostener(Key.Enter);
        ventana.PreviewKeyDown -= deLaOtraVentana;

        Teclado.Sostener(Key.Enter);
        Teclado.Soltar(Key.Enter);
        AplicacionDePrueba.Esperar();
        (ventana.IsVisible, servicio.Abiertas.Count).ShouldBe((true, 0));

        Presionar(Key.Enter);
        (ventana.IsVisible, pregunta.Decision).ShouldBe((false, AntesDeCobrar.Cobrar));
    });

    [Fact]
    public void LaX_CancelaElCobro() => ConLaVentana((ventana, pregunta, _) =>
    {
        ventana.Close();

        pregunta.Decision.ShouldBe(AntesDeCobrar.Cancelar);
    });

    [Fact]
    public void ConElTeclado_SePuedeCobrarSinAbrir() => ConLaVentana((ventana, pregunta, servicio) =>
    {
        Presionar(Key.Tab);
        Con<Button>(ventana, "Abrir").IsKeyboardFocused.ShouldBeTrue();
        Presionar(Key.Tab);
        Con<Button>(ventana, "SinAbrir").IsKeyboardFocused.ShouldBeTrue();
        Presionar(Key.Enter);

        (pregunta.Decision, ventana.IsVisible).ShouldBe((AntesDeCobrar.Cobrar, false));
        servicio.Abiertas.ShouldBeEmpty();
    });

    [Fact]
    public void MientrasAbre_NoSeCierra() => ConLaVentana((ventana, pregunta, servicio) =>
    {
        var espera = new TaskCompletionSource();
        servicio.Espera = espera.Task;
        Presionar(Key.Enter);

        ventana.Close();
        AplicacionDePrueba.Esperar();
        ventana.IsVisible.ShouldBeTrue();

        espera.SetResult();
        AplicacionDePrueba.Esperar();
        (pregunta.Decision, ventana.IsVisible).ShouldBe((AntesDeCobrar.Cobrar, false));
    });

    [Fact]
    public void SiAbrirFalla_LaVentanaSigueConElMensajeYElCursorEnElValor() => ConLaVentana((ventana, pregunta, servicio) =>
    {
        servicio.Error = "La plata para empezar no puede ser negativa.";
        Con<Button>(ventana, "Abrir").Focus();

        Presionar(Key.Enter);

        ventana.IsVisible.ShouldBeTrue();
        (pregunta.Aviso.EstaVisible, pregunta.Aviso.Mensaje).ShouldBe((true, servicio.Error));
        Con<TextBox>(ventana, "Base").IsKeyboardFocused.ShouldBeTrue();
    });

    [Fact]
    public void ConMillones_NoCortaNada()
    {
        var entro = new HechoDeCaja(A(9, 5), RubroDeCaja.Abonos, Money.De(12_500_000m), NumeroDeVenta: 203);
        ConLaVentana(
            (ventana, _, _) =>
            {
                EstanCompletos(ventana, "¿Abrir la caja de hoy?", "Abrir y cobrar", "Cobrar sin abrir");
                SeLeeEntero(ventana, Con<TextBlock>(ventana, "Explicacion"));
                SeLeeEntero(ventana, Descendientes<TextBlock>(Con<ContentControl>(ventana, "Previo")).Single());
                Con<TextBox>(ventana, "Base").ExtentWidth.ShouldBeLessThanOrEqualTo(Con<TextBox>(ventana, "Base").ViewportWidth);
            },
            SinAbrir() with { BaseSugerida = 12_500_000m, Hechos = [entro] });
    }

    // WPF retiene toda ventana creada que nunca se abre, y se pregunta en cada venta.
    [Fact]
    public void SiNoHayQuePreguntar_NoSeCreaLaVentana() => aplicacion.Ejecutar(() =>
    {
        using var servicios = new ServiceCollection()
            .AddLogging()
            .AddSingleton<IServicioDeCaja>(new CajaFalsa { Estado = Abierta() })
            .AddTransient<AbrirAntesDeCobrarViewModel>()
            .BuildServiceProvider();
        int antes = System.Windows.Application.Current.Windows.Count;

        var decision = new VentanasDeCaja(servicios).PreguntarPorLaCajaAsync(() => Task.FromResult(true));

        decision.IsCompletedSuccessfully.ShouldBeTrue();
        decision.GetAwaiter().GetResult().ShouldBe(AntesDeCobrar.Cobrar);
        System.Windows.Application.Current.Windows.Count.ShouldBe(antes);
    });

    private void ConLaVentana(
        Action<VentanaAbrirAntesDeCobrar, AbrirAntesDeCobrarViewModel, CajaFalsa> prueba, EstadoDeCaja? estado = null) =>
        aplicacion.Ejecutar(() =>
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
            var servicio = new CajaFalsa { Estado = estado ?? SinAbrir() };
            var pregunta = new AbrirAntesDeCobrarViewModel(servicio, NullLogger<AbrirAntesDeCobrarViewModel>.Instance);
            pregunta.PreguntarAsync(() => Task.FromResult(true), () => { }).IsCompletedSuccessfully.ShouldBeTrue();
            var ventana = new VentanaAbrirAntesDeCobrar(pregunta);
            AplicacionDePrueba.Mostrar(ventana);
            try
            {
                prueba(ventana, pregunta, servicio);
            }
            finally
            {
                ventana.Close();
                AplicacionDePrueba.Esperar();
            }
        });
}
