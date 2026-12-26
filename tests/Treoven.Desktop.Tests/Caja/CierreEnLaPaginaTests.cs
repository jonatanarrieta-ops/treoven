using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Treoven.Desktop.Tests.Dobles;
using static Treoven.Desktop.Tests.Caja.CajaDePrueba;
using static Treoven.Desktop.Tests.Caja.PantallaDeCaja;
using static Treoven.Desktop.Tests.Dobles.TamanoDePagina;
using static Treoven.Desktop.Tests.Dobles.TextosDibujados;

namespace Treoven.Desktop.Tests.Caja;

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
    [InlineData(AnchoChico, AltoChico)]
    [InlineData(AnchoGrande, AltoGrande)]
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
