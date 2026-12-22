using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Ledger.Desktop.Caja;
using Ledger.Desktop.Tests.Dobles;
using static Ledger.Desktop.Tests.Caja.CajaDePrueba;
using static Ledger.Desktop.Tests.Caja.PantallaDeCaja;
using static Ledger.Desktop.Tests.Dobles.TextosDibujados;

namespace Ledger.Desktop.Tests.Caja;

// Los botones que cierran la caja y a dónde va el foco cuando la vista cambia.
[Collection(nameof(AplicacionDePrueba))]
public sealed class CierreEnLaPaginaTests(AplicacionDePrueba aplicacion)
{
    [Fact]
    public void AlCerrarLaCaja_ElFocoQuedaEnVolverAAbrir() => Abrir(aplicacion, Abierta(), (marco, caja) =>
    {
        var ventana = new TaskCompletionSource<bool>();
        caja.Ventanas.Ventana = ventana.Task;
        Boton(marco, "Cerrar caja").Focus().ShouldBeTrue();
        Presionar(Key.Enter);
        caja.Servicio.Estado = CerradaHoy();
        ventana.SetResult(true);
        AplicacionDePrueba.Esperar();

        Boton(marco, "Volver a abrir").IsKeyboardFocused.ShouldBeTrue();
        EstanCompletos(marco, "Faltaron", "$ 428.000");
    });

    [Fact]
    public void AlCerrarLaPendiente_ElFocoPasaALaPlataParaEmpezar() => Abrir(aplicacion, SinCerrar(), (marco, caja) =>
    {
        var ventana = new TaskCompletionSource<bool>();
        caja.Ventanas.Ventana = ventana.Task;
        Boton(marco, "Cerrar la del lunes").Focus().ShouldBeTrue();
        Presionar(Key.Enter);
        caja.Servicio.Estado = SinAbrir();
        ventana.SetResult(true);
        AplicacionDePrueba.Esperar();

        Con<TextBox>(marco, "Base").IsKeyboardFocused.ShouldBeTrue();
    });

    [Fact]
    public void AlPasarLaMedianoche_ElFocoDeLaListaPasaACerrarLaPendiente() => Abrir(aplicacion, Abierta(), (marco, caja) =>
    {
        ((UIElement)Lista(marco).ItemContainerGenerator.ContainerFromIndex(2)).Focus().ShouldBeTrue();
        caja.Reloj.Ahora = caja.Reloj.Ahora.AddDays(1);
        caja.Servicio.Estado = SinAbrir() with { Hoy = Hoy.AddDays(1), SinCerrar = caja.Servicio.Estado.DeHoy };

        caja.ViewModel.RevisarElDiaAsync().IsCompletedSuccessfully.ShouldBeTrue();
        AplicacionDePrueba.Esperar();

        Boton(marco, "Cerrar la del martes").IsKeyboardFocused.ShouldBeTrue();
    });

    [Theory]
    [InlineData(818, 562)]
    [InlineData(1018, 662)]
    public void LosBotones_CabenEnteros(double ancho, double alto) => Abrir(
        aplicacion,
        Abierta(),
        (marco, caja) =>
        {
            EstanCompletos(marco, "Meter o sacar plata", "Cerrar caja");
            caja.Servicio.Estado = SinCerrar() with { SinCerrar = Dia(16, 12_500_000m) };
            caja.ViewModel.CargarAsync().IsCompletedSuccessfully.ShouldBeTrue();
            AplicacionDePrueba.Esperar();
            EstanCompletos(marco, "Cerrar la del miércoles", "La caja del miércoles 16 quedó sin cerrar");
        },
        ancho,
        alto);
}
