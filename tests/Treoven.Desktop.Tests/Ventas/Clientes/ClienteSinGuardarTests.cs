using System.Globalization;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Desktop.Tests.Ventas.Lista;
using Treoven.Desktop.Ventas;
using Treoven.Desktop.Ventas.Clientes;
using static Treoven.Desktop.Tests.Ventas.Clientes.DatosDeClientes;

namespace Treoven.Desktop.Tests.Ventas.Clientes;

public sealed class ClienteSinGuardarTests
{
    private readonly DialogosFalsos _dialogos = new();
    private readonly NavegadorFalso _navegador = new();
    private readonly ClientesViewModel _vm;
    private readonly EditorDeClienteViewModel _editor;

    public ClienteSinGuardarTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var clientes = new ClientesFalsos();
        var reloj = new RelojFijo(Ahora);
        _editor = new EditorDeClienteViewModel(clientes, new HistorialFalso(), _dialogos, _navegador, new VentaPorAbrir(), reloj);
        _vm = new ClientesViewModel(clientes, _editor, reloj);
    }

    [Theory]
    [InlineData("otro")]
    [InlineData("nuevo")]
    [InlineData("cerrar")]
    [InlineData("venta")]
    public async Task ConCambiosSinGuardar_PreguntaAntesDePerderlos(string accion)
    {
        await AbrirAsync(creando: false);
        string nombre = _editor.Nombre;
        var cliente = _editor.Cliente;
        _editor.Nombre = "Otro nombre";
        _dialogos.Confirmar = false;

        await IrseAsync(accion);

        _dialogos.UltimoMensaje.ShouldBe($"Los cambios de \"{nombre}\" no se han guardado. Si sigue, se pierden.");
        (_editor.Cliente, _editor.Nombre, _editor.CreandoCliente).ShouldBe((cliente, "Otro nombre", false));
        _navegador.Pagina.ShouldBeNull();

        _dialogos.Confirmar = true;
        await IrseAsync(accion);

        (_editor.Nombre != "Otro nombre" || _navegador.Pagina is not null).ShouldBeTrue();
    }

    [Fact]
    public async Task SinCambios_NoPregunta()
    {
        foreach (string accion in new[] { "otro", "nuevo", "cerrar" })
        {
            await AbrirAsync(creando: false);
            _vm.AdvertenciaAlSalir.ShouldBeNull();

            await IrseAsync(accion);
        }

        _dialogos.Preguntas.ShouldBe(0);
    }

    [Fact]
    public async Task ClienteNuevoAMedias_AvisaAlSalirDeLaPagina()
    {
        await AbrirAsync(creando: true);
        _vm.AdvertenciaAlSalir.ShouldBeNull();

        _editor.Nombre = "Marta";

        _vm.AdvertenciaAlSalir.ShouldBe("El cliente nuevo no se ha guardado. Si sigue, se pierde.");
    }

    private async Task AbrirAsync(bool creando)
    {
        await _vm.CargarAsync();
        if (creando)
        {
            _editor.NuevoClienteCommand.Execute(null);
        }
        else
        {
            await _vm.ElegirCommand.ExecuteAsync(_vm.Clientes[0]);
        }
    }

    private Task IrseAsync(string accion) => accion switch
    {
        "otro" => _vm.ElegirCommand.ExecuteAsync(_vm.Clientes[1]),
        "nuevo" => _editor.NuevoClienteCommand.ExecuteAsync(null),
        "cerrar" => _editor.CerrarCommand.ExecuteAsync(null),
        _ => _editor.AbrirVentaCommand.ExecuteAsync(_editor.Historial[0]),
    };
}
