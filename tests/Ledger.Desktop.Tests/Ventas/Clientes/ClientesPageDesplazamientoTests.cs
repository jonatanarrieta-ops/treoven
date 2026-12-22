using System.Windows.Controls;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Ventas.Clientes;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;
using static Ledger.Desktop.Tests.Ventas.Clientes.PantallaDeClientes;

namespace Ledger.Desktop.Tests.Ventas.Clientes;

// Qué parte de una lista larga queda a la vista al elegir, filtrar o cambiar el tamaño de la ventana.
[Collection(nameof(AplicacionDePrueba))]
public sealed class ClientesPageDesplazamientoTests(AplicacionDePrueba aplicacion)
{
    private readonly ClientesFalsos _clientes = new();

    // Al abrir el panel caben menos columnas y la tarjeta cambia de fila.
    [Fact]
    public void LaTarjetaElegida_SigueALaVistaYConElFoco()
    {
        _clientes.Llenar(300);

        ConLaPagina((marco, vm) =>
        {
            Deslizar(marco, 4000);
            var elegida = Tarjetas(marco).First(t => EstaALaVista(marco, t));
            var cliente = (TarjetaDeCliente)elegida.DataContext;
            elegida.Focus();

            Tocar(elegida);
            LaElegida(marco, cliente).IsKeyboardFocused.ShouldBeTrue();

            vm.Editor.GuardarCommand.Execute(null);
            AplicacionDePrueba.Esperar();
            LaElegida(marco, cliente);

            vm.Editor.CerrarCommand.Execute(null);
            AplicacionDePrueba.Esperar();
            LaElegida(marco, cliente);
        });
    }

    [Fact]
    public void CerrarElPanelConOtraVentanaEncima_NoIntentaQuitarleElFoco()
    {
        _clientes.Llenar(3);

        ConLaPagina((marco, vm) =>
        {
            Tocar(Tarjetas(marco)[0]);
            var buscador = Descendientes<TextBox>(marco).Single(t => t.Name == "Buscador");
            AplicacionDePrueba.ConOtraVentanaEncima(buscador, () => vm.Editor.CerrarCommand.Execute(null));
        });
    }

    // Al cambiar el ancho cambian las columnas y la elegida pasa a otra fila.
    [Fact]
    public void CambiarElAnchoDeLaVentana_ConElPanelAbierto_NoPierdeLaElegida()
    {
        _clientes.Llenar(300);

        ConLaPagina((marco, _) =>
        {
            Deslizar(marco, 4000);
            var elegida = Tarjetas(marco).First(t => EstaALaVista(marco, t));
            var cliente = (TarjetaDeCliente)elegida.DataContext;
            Tocar(elegida);

            marco.Width = 818;
            AplicacionDePrueba.Esperar();
            LaElegida(marco, cliente);

            marco.Width = 1500;
            AplicacionDePrueba.Esperar();
            LaElegida(marco, cliente);
        }, 1500);
    }

    // Con menos alto la fila de la elegida queda por debajo del borde, aunque las columnas no cambien.
    [Fact]
    public void CambiarSoloElAltoDeLaVentana_ConElPanelAbierto_NoPierdeLaElegida()
    {
        _clientes.Llenar(300);

        ConLaPagina((marco, _) =>
        {
            marco.Height = 862;
            AplicacionDePrueba.Esperar();
            Tocar(Tarjetas(marco)[0]);
            Deslizar(marco, 4000);
            var elegida = Tarjetas(marco).Last(t => EstaALaVista(marco, t));
            var cliente = (TarjetaDeCliente)elegida.DataContext;
            Tocar(elegida);

            marco.Height = 562;
            AplicacionDePrueba.Esperar();

            LaElegida(marco, cliente);
        }, alto: 900);
    }

    // El aviso le quita alto a la lista, pero la ventana es la misma: lo que se estaba mirando no se mueve.
    [Fact]
    public void AlAparecerUnAviso_LaListaNoSeDesliza()
    {
        _clientes.Llenar(300);

        ConLaPagina((marco, vm) =>
        {
            Tocar(Tarjetas(marco)[0]);
            Deslizar(marco, 4000);
            double alto = ListaDe(marco).ActualHeight;

            vm.Editor.Aviso.MostrarError("No se pudo guardar.");
            AplicacionDePrueba.Esperar();

            ListaDe(marco).ActualHeight.ShouldBeLessThan(alto);
            Barra(marco).VerticalOffset.ShouldBe(4000);
        });
    }

    [Fact]
    public void TocarUnaTarjetaQueSeVe_NoMueveLaLista()
    {
        _clientes.Llenar(300);

        ConLaPagina((marco, vm) =>
        {
            Tocar(Tarjetas(marco)[0]);
            Deslizar(marco, 4000);
            var otra = Tarjetas(marco).Last(t => EstaALaVista(marco, t));

            Tocar(otra);

            Barra(marco).VerticalOffset.ShouldBe(4000);
        });
    }

    // Los que más deben van primero: quedarse a mitad de la lista los escondería.
    [Fact]
    public void AlCambiarElFiltro_LaListaVuelveArriba()
    {
        _clientes.Llenar(200);

        ConLaPagina((marco, vm) =>
        {
            Deslizar(marco, 400);

            vm.SoloQueDeben = true;
            AplicacionDePrueba.Esperar();

            Barra(marco).VerticalOffset.ShouldBe(0);
        });
    }

    private void ConLaPagina(Action<Frame, ClientesViewModel> prueba, double ancho = 818, double alto = 660) =>
        Abrir(aplicacion, _clientes, new HistorialFalso(), prueba, ancho, alto);
}
