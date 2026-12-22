using System.Globalization;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using Ledger.Desktop.Caja;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Domain.Caja;
using static Ledger.Desktop.Tests.Caja.PantallaDeCaja;
using static Ledger.Desktop.Tests.Dobles.TextosDibujados;

namespace Ledger.Desktop.Tests.Caja;

[Collection(nameof(AplicacionDePrueba))]
public sealed class VentanaMoverPlataTests(AplicacionDePrueba aplicacion)
{
    [Fact]
    public void ConElTeclado_RegistraYSeCierra() => ConLaVentana((ventana, mover, servicio) =>
    {
        Con<TextBox>(ventana, "Valor").IsKeyboardFocused.ShouldBeTrue();
        ((TextBox)Keyboard.FocusedElement).SelectedText = "150000";
        Presionar(Key.Tab);
        ((TextBox)Keyboard.FocusedElement).SelectedText = "Consignación en el banco";
        AplicacionDePrueba.Esperar();
        Presionar(Key.Enter);

        servicio.Movimientos.ShouldBe([(TipoDeMovimientoDeCaja.Retiro, 150_000m, "Consignación en el banco")]);
        (mover.SeRegistro, ventana.IsVisible).ShouldBe((true, false));
    });

    [Fact]
    public void Esc_CierraSinRegistrar() => ConLaVentana((ventana, mover, servicio) =>
    {
        Presionar(Key.Escape);

        ventana.IsVisible.ShouldBeFalse();
        servicio.Movimientos.ShouldBeEmpty();
        mover.SeRegistro.ShouldBeFalse();
    });

    [Fact]
    public void MientrasRegistra_NoSeCierra() => ConLaVentana((ventana, mover, servicio) =>
    {
        var espera = new TaskCompletionSource();
        servicio.Espera = espera.Task;
        (mover.Valor, mover.Motivo) = ("50.000", "Otra cosa");
        mover.RegistrarCommand.Execute(null);

        ventana.Close();
        AplicacionDePrueba.Esperar();
        ventana.IsVisible.ShouldBeTrue();

        espera.SetResult();
        AplicacionDePrueba.Esperar();
        ventana.IsVisible.ShouldBeFalse();
    });

    [Fact]
    public void ConMillones_NoCortaNada() => ConLaVentana((ventana, mover, _) =>
    {
        mover.Valor = "12.500.000";
        AplicacionDePrueba.Esperar();

        EstanCompletos(ventana, "Sacar $ 12.500.000", "Cancelar", "En el cajón quedarían −$\u00a012.070.000.");
    });

    // El tema le pone a toda ventana un tamaño mínimo mayor que el de esta.
    [Fact]
    public void LaVentana_MideLoDeLaMaqueta() => ConLaVentana((ventana, _, _) =>
    {
        var cancelar = Con<Button>(ventana, "Cancelar");
        double abajo = cancelar.TranslatePoint(new(0, cancelar.ActualHeight), ventana).Y;

        (ventana.ActualHeight - abajo).ShouldBeInRange(16, 22);
        ventana.ActualWidth.ShouldBe(380, 1);
    });

    // La lista desplegable borra su texto cuando le cambian las opciones.
    [Fact]
    public void CambiarDeCaso_ConservaElMotivoEscritoAMano() => ConLaVentana((ventana, mover, _) =>
    {
        mover.Motivo = "Regalo de Navidad";
        Con<RadioButton>(ventana, "Meter").IsChecked = true;
        AplicacionDePrueba.Esperar();

        Con<ComboBox>(ventana, "Motivo").Text.ShouldBe("Regalo de Navidad");
        mover.Motivo.ShouldBe("Regalo de Navidad");
        Con<ComboBox>(ventana, "Motivo").Items.Cast<string>().ShouldBe(["Sencillo para dar vueltas"]);
    });

    [Fact]
    public void SinMotivo_LlevaElCursorAEl() => ConLaVentana((ventana, mover, _) =>
    {
        mover.Valor = "50.000";
        Presionar(Key.Enter);

        Con<ComboBox>(ventana, "Motivo").IsKeyboardFocusWithin.ShouldBeTrue();
        mover.Aviso.Mensaje.ShouldBe("Escriba el motivo.");
    });

    // Mientras se registra los campos están desactivados: el foco se lleva cuando ya se pueden usar otra vez.
    [Theory]
    [InlineData("Motivo", false)]
    [InlineData("Motivo", true)]
    [InlineData("Registrar", false)]
    [InlineData("Registrar", true)]
    public void SiElServicioLoRechaza_ElFocoVuelveAlValor(string desde, bool conDemora) => ConLaVentana((ventana, mover, servicio) =>
    {
        var espera = new TaskCompletionSource();
        servicio.Espera = conDemora ? espera.Task : Task.CompletedTask;
        servicio.Error = "No puede sacar más de lo que debe haber en el cajón.";
        (mover.Valor, mover.Motivo) = ("900.000", "Otra cosa");
        Con<Control>(ventana, desde).Focus();
        Con<Control>(ventana, desde).IsKeyboardFocusWithin.ShouldBeTrue();

        Presionar(Key.Enter);
        espera.SetResult();
        AplicacionDePrueba.Esperar();

        mover.Aviso.Mensaje.ShouldBe(servicio.Error);
        Con<TextBox>(ventana, "Valor").IsKeyboardFocused.ShouldBeTrue();
    });

    [Fact]
    public void ElMotivo_DiceSuNombre() => ConLaVentana((ventana, _, _) =>
    {
        Con<ComboBox>(ventana, "Motivo").Focus();

        UIElementAutomationPeer.CreatePeerForElement((UIElement)Keyboard.FocusedElement).GetName().ShouldBe("Motivo");
    });

    [Fact]
    public void Tab_EntraPorElCasoElegido_YLasFlechasLoCambian() => ConLaVentana((ventana, mover, _) =>
    {
        var (meter, sacar) = (Con<RadioButton>(ventana, "Meter"), Con<RadioButton>(ventana, "Sacar"));
        Con<TextBox>(ventana, "Valor").Focus().ShouldBeTrue();

        Teclado.Presionar(Key.Tab, mayus: true);
        sacar.IsKeyboardFocused.ShouldBeTrue();
        Presionar(Key.Left);
        (meter.IsKeyboardFocused, mover.EsEntrada).ShouldBe((true, true));
        Presionar(Key.Left);
        (sacar.IsKeyboardFocused, mover.EsEntrada).ShouldBe((true, false));
        Presionar(Key.Right);
        (meter.IsKeyboardFocused, mover.EsEntrada).ShouldBe((true, true));

        Presionar(Key.Tab);
        Con<TextBox>(ventana, "Valor").IsKeyboardFocused.ShouldBeTrue();
        Teclado.Presionar(Key.Tab, mayus: true);
        meter.IsKeyboardFocused.ShouldBeTrue();
    });

    // Si lo escrito se sumara a lo que había, "150000" sobre "50000" serían millones.
    [Theory]
    [InlineData("Motivo", true)]
    [InlineData("Sacar", false)]
    public void AlVolverAlValorConTab_LoQueSeEscribaLoReemplaza(string desde, bool mayus) => ConLaVentana((ventana, mover, _) =>
    {
        mover.Valor = "50000";
        Con<Control>(ventana, desde).Focus();

        Teclado.Presionar(Key.Tab, mayus);
        AplicacionDePrueba.Esperar();

        var valor = Con<TextBox>(ventana, "Valor");
        (valor.IsKeyboardFocused, valor.SelectedText).ShouldBe((true, "50000"));
    });

    private void ConLaVentana(Action<VentanaMoverPlata, MoverPlataViewModel, CajaFalsa> prueba) => aplicacion.Ejecutar(() =>
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var servicio = new CajaFalsa { Estado = CajaDePrueba.Abierta() };
        var mover = new MoverPlataViewModel(servicio);
        mover.CargarAsync(430_000m).IsCompletedSuccessfully.ShouldBeTrue();
        var ventana = new VentanaMoverPlata(mover);
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            prueba(ventana, mover, servicio);
        }
        finally
        {
            ventana.Close();
            AplicacionDePrueba.Esperar();
        }
    });
}
