using System.Globalization;
using Ledger.Application.Ventas;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Tests.Ventas.Lista;
using Ledger.Desktop.Ventas;
using Ledger.Desktop.Ventas.Clientes;
using Ledger.Desktop.Ventas.Lista;
using Ledger.Domain.Ventas;
using static Ledger.Desktop.Tests.Ventas.Clientes.DatosDeClientes;

namespace Ledger.Desktop.Tests.Ventas.Clientes;

public sealed class ClientesViewModelTests
{
    private readonly ClientesFalsos _clientes = new();
    private readonly HistorialFalso _historial = new();
    private readonly DialogosFalsos _dialogos = new();
    private readonly NavegadorFalso _navegador = new();
    private readonly VentaPorAbrir _ventaPorAbrir = new();
    private readonly RelojConPausas _reloj = new(Ahora);
    private readonly ClientesViewModel _vm;

    public ClientesViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _vm = new ClientesViewModel(
            _clientes, new EditorDeClienteViewModel(_clientes, _historial, _dialogos, _navegador, _ventaPorAbrir, _reloj), _reloj);
    }

    [Fact]
    public async Task Cargar_MuestraTodosConLosQueDebenPrimero()
    {
        await _vm.CargarAsync();

        _clientes.UltimoFiltro.ShouldBe(new FiltroClientes(string.Empty, false));
        _vm.Clientes.Select(c => c.Cliente.Nombre).ShouldBe(["Laura", "Carolina"]);
        _vm.Editor.EstaAbierto.ShouldBeFalse();
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(2, true)]
    public async Task Resumen_CuentaLosVencidos(int vencidos, bool hay)
    {
        _clientes.Vencidos = vencidos;

        await _vm.CargarAsync();

        _vm.LeDeben.ShouldBe("$ 70.000");
        _vm.ClientesQueDeben.ShouldBe(1);
        _vm.ClientesVencidos.ShouldBe(vencidos);
        _vm.HayVencidos.ShouldBe(hay);
        _vm.NombreDeVencidos.ShouldBe($"Más de {Cartera.DiasDeVencimiento} días");
    }

    // El total, en pesos enteros como en Inicio y Balance; lo de cada cliente, exacto.
    [Fact]
    public async Task LeDeben_ConCentavos_VaEnPesosEnteros()
    {
        _clientes.Todos[0] = Cliente(Laura, "Laura", Deuda(70_000.50m));

        await _vm.CargarAsync();

        _vm.LeDeben.ShouldBe("$ 70.001");
        _vm.Clientes[0].Cliente.Deuda!.Saldo.ShouldBe(70_000.50m);
        _vm.Clientes[0].Lectura.ShouldContain("$ 70.000,50");
    }

    [Fact]
    public async Task FiltroDeben_MuestraSoloLosQueDeben()
    {
        await _vm.CargarAsync();

        _vm.SoloQueDeben = true;

        _vm.Clientes.Select(c => c.Cliente.Nombre).ShouldBe(["Laura"]);
        _vm.LeDeben.ShouldBe("$ 70.000");
    }

    [Fact]
    public async Task BusquedasCruzadas_QuedaLaUltimaPedida()
    {
        await _vm.CargarAsync();
        _clientes.Retener = true;

        _vm.SoloQueDeben = true;
        _vm.SoloQueDeben = false;
        _clientes.Responder(1);
        _clientes.Responder(0);

        _vm.Clientes.Count.ShouldBe(2);
    }

    [Theory]
    [InlineData("", false, "Todavía no hay clientes.")]
    [InlineData("", true, "Nadie le debe.")]
    [InlineData("zzz", false, "No hay clientes con estos filtros.")]
    public async Task SinResultados_DiceElMotivo(string texto, bool soloQueDeben, string mensaje)
    {
        _clientes.Todos.Clear();
        _vm.Texto = texto;
        _vm.SoloQueDeben = soloQueDeben;

        await _vm.CargarAsync();

        _vm.SinResultados.ShouldBeTrue();
        _vm.MensajeVacio.ShouldBe(mensaje);
    }

    [Fact]
    public async Task ElegirCliente_CargaSusDatosYSuHistorial()
    {
        await _vm.CargarAsync();

        await ElegirAsync(Laura);

        _vm.Editor.EstaAbierto.ShouldBeTrue();
        _vm.Editor.Nombre.ShouldBe("Laura");
        _vm.Editor.Contacto.ShouldBe("300");
        _vm.Editor.Cliente!.Debe.ShouldBe("$ 70.000");
        _vm.Editor.Resumen.ShouldBe("2 compras por $ 120.000");
        _historial.UltimoFiltro!.ClienteId.ShouldBe(Laura);
        _vm.Editor.Historial.ShouldHaveSingleItem().Titulo.ShouldBe("N° 9 · 2 dic.");
    }

    [Fact]
    public async Task AbrirVenta_PideLaVentaYNavegaAVentas()
    {
        await _vm.CargarAsync();
        await ElegirAsync(Laura);

        _vm.Editor.AbrirVentaCommand.Execute(_vm.Editor.Historial[0]);

        _navegador.Pagina.ShouldBe(typeof(VentasPage));
        _ventaPorAbrir.Tomar().ShouldBe(new VentaElegida(VentaDeLaura, 9));
        _ventaPorAbrir.Tomar().ShouldBeNull();
    }

    [Theory]
    [InlineData(true, "")]
    [InlineData(false, "Laura")]
    public async Task NuevoCliente_QueNoEntraEnLosFiltros_LosQuitaYLoMuestra(bool soloQueDeben, string texto)
    {
        _vm.SoloQueDeben = soloQueDeben;
        _vm.Texto = texto;
        await _vm.CargarAsync();
        _vm.Editor.NuevoClienteCommand.Execute(null);
        _vm.Editor.Titulo.ShouldBe("Nuevo cliente");
        _vm.Editor.Nombre = "Marta";

        await _vm.Editor.GuardarCommand.ExecuteAsync(null);

        _clientes.Creado.ShouldBe(("Marta", string.Empty));
        (_vm.SoloQueDeben, _vm.Texto).ShouldBe((false, string.Empty));
        _vm.Editor.Cliente!.Cliente.Id.ShouldBe(Marta);
        _vm.Editor.CreandoCliente.ShouldBeFalse();
        _vm.Editor.Aviso.Mensaje.ShouldBe("Cliente creado.");

        // Quitar el texto no es una búsqueda de alguien: pasada la pausa del buscador, el aviso sigue.
        _reloj.TerminarPausas().ShouldBe(texto.Length > 0 ? 1 : 0);
        _vm.Editor.Aviso.EstaVisible.ShouldBeTrue();
        _vm.Editor.Cliente!.Cliente.Id.ShouldBe(Marta);
    }

    [Fact]
    public async Task GuardarDatos_DejaElClienteElegidoActualizaLaTarjetaYAvisa()
    {
        await _vm.CargarAsync();
        await ElegirAsync(Laura);
        _vm.Editor.Nombre = " Laura Gómez ";

        await _vm.Editor.GuardarCommand.ExecuteAsync(null);

        _vm.Clientes[0].Cliente.Nombre.ShouldBe("Laura Gómez");
        _vm.Editor.Cliente.ShouldBe(_vm.Clientes[0]);
        _vm.Editor.Titulo.ShouldBe("Laura Gómez");
        _vm.Editor.Nombre.ShouldBe("Laura Gómez");
        _vm.Editor.Historial.Count.ShouldBe(1);
        _vm.Editor.Aviso.Mensaje.ShouldBe("Datos del cliente guardados.");
        _vm.Editor.Aviso.EstaVisible.ShouldBeTrue();
    }

    [Fact]
    public async Task Eliminar_QuitaLaTarjetaYCierraElPanel()
    {
        await _vm.CargarAsync();
        await ElegirAsync(Carolina);

        await _vm.Editor.EliminarCommand.ExecuteAsync(null);

        _clientes.Eliminado.ShouldBe(Carolina);
        _vm.Clientes.ShouldHaveSingleItem().Cliente.Id.ShouldBe(Laura);
        _vm.Editor.EstaAbierto.ShouldBeFalse();
        _vm.Editor.Aviso.Mensaje.ShouldBe("Cliente eliminado.");
        _vm.Editor.Aviso.EstaVisible.ShouldBeTrue();
    }

    [Fact]
    public async Task RecargarLaLista_MientrasSeEscribe_NoBorraLoEscrito()
    {
        await _vm.CargarAsync();
        await ElegirAsync(Laura);
        _vm.Editor.Nombre = "Laura Gómez";
        _clientes.Todos[0] = _clientes.Todos[0] with { Deuda = Deuda(50_000m) };

        _vm.SoloQueDeben = true;

        _vm.Editor.Cliente!.Debe.ShouldBe("$ 50.000");
        _vm.Editor.Nombre.ShouldBe("Laura Gómez");
        _vm.Editor.Historial.Count.ShouldBe(1);
    }

    [Fact]
    public async Task ElElegidoYaNoEntraEnElFiltro_SeCierraSuPanel()
    {
        await _vm.CargarAsync();
        await ElegirAsync(Carolina);

        _vm.SoloQueDeben = true;

        _vm.Editor.EstaAbierto.ShouldBeFalse();
    }

    [Theory]
    [InlineData(true, "")]
    [InlineData(false, "Laura")]
    public async Task ElElegidoYaNoEntraEnElFiltro_ConCambiosSinGuardar_SuPanelSigue(bool soloQueDeben, string texto)
    {
        await _vm.CargarAsync();
        await ElegirAsync(Carolina);
        _vm.Editor.Contacto = "311";

        _vm.SoloQueDeben = soloQueDeben;
        _vm.Texto = texto;
        await _vm.CargarAsync();

        _vm.Clientes.ShouldHaveSingleItem().Cliente.Id.ShouldBe(Laura);
        _vm.Editor.Cliente!.Cliente.Id.ShouldBe(Carolina);
        _vm.Editor.Contacto.ShouldBe("311");

        await _vm.Editor.GuardarCommand.ExecuteAsync(null);

        _clientes.Editado.ShouldBe((Carolina, "Carolina", "311"));
        _vm.Editor.EstaAbierto.ShouldBeFalse();
        _vm.Editor.Aviso.Mensaje.ShouldBe("Datos del cliente guardados.");
    }

    [Fact]
    public async Task BorrarElContacto_SeEnviaVacio()
    {
        await _vm.CargarAsync();
        await ElegirAsync(Laura);
        _vm.Editor.Contacto = string.Empty;

        await _vm.Editor.GuardarCommand.ExecuteAsync(null);

        _clientes.Editado.ShouldBe((Laura, "Laura", string.Empty));
        _vm.Editor.Contacto.ShouldBeEmpty();
    }

    [Fact]
    public async Task FiltrarMientrasSeCreaUnCliente_NoBorraLoEscrito()
    {
        await _vm.CargarAsync();
        _vm.Editor.NuevoClienteCommand.Execute(null);
        _vm.Editor.Nombre = "Marta";

        _vm.SoloQueDeben = true;

        _vm.Editor.CreandoCliente.ShouldBeTrue();
        _vm.Editor.Nombre.ShouldBe("Marta");
    }

    // La lista no espera al historial: con la orden apagada mientras lee, el segundo toque se perdería.
    [Fact]
    public async Task ElegirOtro_MientrasSeLeeElHistorial_NoSeIgnora()
    {
        await _vm.CargarAsync();
        _historial.Retener = true;

        _vm.ElegirCommand.Execute(_vm.Clientes[0]);
        _vm.ElegirCommand.CanExecute(_vm.Clientes[1]).ShouldBeTrue();
        _vm.ElegirCommand.Execute(_vm.Clientes[1]);
        _historial.Responder(1);
        _historial.Responder(0);

        _vm.Editor.Cliente!.Cliente.Id.ShouldBe(Carolina);
        _vm.Editor.Historial.ShouldHaveSingleItem().Venta.Numero.ShouldBe(5);
    }

    [Fact]
    public async Task ElegirCliente_OcultaElAvisoDeLoAnterior()
    {
        await _vm.CargarAsync();
        await ElegirAsync(Laura);
        await _vm.Editor.GuardarCommand.ExecuteAsync(null);

        await ElegirAsync(Carolina);

        _vm.Editor.Aviso.EstaVisible.ShouldBeFalse();
    }

    private Task ElegirAsync(Guid id) => _vm.ElegirCommand.ExecuteAsync(_vm.Clientes.Single(c => c.Cliente.Id == id));
}
