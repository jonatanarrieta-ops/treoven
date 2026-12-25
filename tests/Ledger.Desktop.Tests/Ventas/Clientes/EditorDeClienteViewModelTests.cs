using System.Globalization;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Tests.Ventas.Lista;
using Ledger.Desktop.Ventas;
using Ledger.Desktop.Ventas.Clientes;
using Wpf.Ui.Controls;
using static Ledger.Desktop.Tests.Ventas.Clientes.DatosDeClientes;

namespace Ledger.Desktop.Tests.Ventas.Clientes;

public sealed class EditorDeClienteViewModelTests
{
    // Si la acción esperara una lectura que nadie responde, la prueba no terminaría.
    private static readonly TimeSpan Limite = TimeSpan.FromSeconds(5);

    private readonly ClientesFalsos _clientes = new();
    private readonly HistorialFalso _historial = new();
    private readonly DialogosFalsos _dialogos = new();
    private readonly NavegadorFalso _navegador = new();
    private readonly ClientesViewModel _vm;
    private readonly EditorDeClienteViewModel _editor;

    public EditorDeClienteViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var reloj = new RelojFijo(Ahora);
        _editor = new EditorDeClienteViewModel(_clientes, _historial, _dialogos, _navegador, new VentaPorAbrir(), reloj);
        _vm = new ClientesViewModel(_clientes, _editor, reloj);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Guardar_ErrorDelServicio_SeMuestraYConservaLoEscrito(bool creando)
    {
        await AbrirAsync(creando);
        _clientes.Error = "Ya existe un cliente llamado \"Marta\".";
        _editor.Nombre = "Marta";

        await _editor.GuardarCommand.ExecuteAsync(null);

        _editor.Aviso.Mensaje.ShouldBe(_clientes.Error);
        _editor.Aviso.Severidad.ShouldBe(InfoBarSeverity.Error);
        _editor.Nombre.ShouldBe("Marta");
        _editor.CreandoCliente.ShouldBe(creando);
    }

    [Fact]
    public async Task Eliminar_PideConfirmacion()
    {
        await AbrirAsync(creando: false);
        _dialogos.Confirmar = false;

        await _editor.EliminarCommand.ExecuteAsync(null);

        _clientes.Eliminado.ShouldBeNull();
        _dialogos.Preguntas.ShouldBe(1);
        _editor.EstaAbierto.ShouldBeTrue();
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

    [Fact]
    public async Task HistorialesCruzados_QuedaElDelUltimoElegido()
    {
        await _vm.CargarAsync();
        _historial.Retener = true;

        var primero = _editor.MostrarAsync(_vm.Clientes[1]);
        var segundo = _editor.MostrarAsync(_vm.Clientes[0]);
        _historial.Responder(1);
        _historial.Responder(0);
        await Task.WhenAll(primero, segundo);

        _editor.Cliente!.Cliente.Id.ShouldBe(Laura);
        _editor.Historial.ShouldHaveSingleItem().Venta.Numero.ShouldBe(9);
    }

    [Fact]
    public async Task HistorialQueLlegaConElPanelCerrado_SeIgnora()
    {
        await _vm.CargarAsync();
        _historial.Retener = true;

        var lectura = _editor.MostrarAsync(_vm.Clientes[0]);
        _editor.CerrarCommand.Execute(null);
        _editor.NuevoClienteCommand.Execute(null);
        _historial.Responder(0);
        await lectura;

        _editor.Historial.ShouldBeEmpty();
        _editor.Cliente.ShouldBeNull();
    }

    [Fact]
    public async Task SiFallaElHistorial_VolverATocarLaTarjetaLoLeeSinBorrarLoEscrito()
    {
        await _vm.CargarAsync();
        _historial.LecturasQueFallan = 1;
        await Should.ThrowAsync<InvalidOperationException>(() => _vm.ElegirCommand.ExecuteAsync(_vm.Clientes[0]));
        _editor.Cliente!.Cliente.Id.ShouldBe(Laura);
        _editor.Nombre = "Laura Gómez";

        await _vm.ElegirCommand.ExecuteAsync(_vm.Clientes[0]);

        _editor.Historial.Count.ShouldBe(1);
        _editor.Nombre.ShouldBe("Laura Gómez");
    }

    [Theory]
    [InlineData("crear", "Marta: Cliente creado.")]
    [InlineData("editar", "Laura: Datos del cliente guardados.")]
    [InlineData("eliminar", "Laura: Cliente eliminado.")]
    public async Task ElegirOtro_ConUnaAccionPendiente_NoCambiaDeClienteNiVuelveAlAnterior(string cual, string aviso)
    {
        await AbrirAsync(cual == "crear");
        _clientes.Pendiente = new TaskCompletionSource();

        var accion = HacerAsync(cual);
        await _vm.ElegirCommand.ExecuteAsync(_vm.Clientes[1]);
        _clientes.Pendiente.SetResult();
        await accion.WaitAsync(Limite, TestContext.Current.CancellationToken);

        ElAfectado(cual);
        _editor.Cliente!.Cliente.Id.ShouldBe(Carolina);
        _editor.Nombre.ShouldBe("Carolina");
        _editor.Aviso.Mensaje.ShouldBe(aviso);
        _editor.Aviso.EstaVisible.ShouldBeTrue();
    }

    [Fact]
    public async Task ElegirOtro_ConLaPreguntaAbierta_EliminaAlPrimero()
    {
        await AbrirAsync(creando: false);
        _dialogos.AlPreguntar = () => _vm.ElegirCommand.Execute(_vm.Clientes[1]);

        await _editor.EliminarCommand.ExecuteAsync(null);

        _clientes.Eliminado.ShouldBe(Laura);
        _editor.Cliente!.Cliente.Id.ShouldBe(Carolina);
    }

    [Fact]
    public async Task ErrorDeUnClienteQueYaNoSeVe_DiceDeCualEs()
    {
        await AbrirAsync(creando: false);
        _clientes.Pendiente = new TaskCompletionSource();
        _clientes.Error = "Este cliente tiene ventas registradas y no se puede eliminar.";

        var accion = HacerAsync("eliminar");
        await _vm.ElegirCommand.ExecuteAsync(_vm.Clientes[1]);
        _clientes.Pendiente.SetResult();
        await accion;

        _editor.Aviso.Mensaje.ShouldBe($"Laura: {_clientes.Error}");
    }

    // Como si el segundo clic se adelantara a que el botón se apague: la orden no mira CanExecute.
    [Theory]
    [InlineData("crear")]
    [InlineData("editar")]
    [InlineData("eliminar")]
    public async Task DosVecesMientrasSeGuarda_SeHaceUnaSola(string cual)
    {
        await AbrirAsync(cual == "crear");
        _clientes.Pendiente = new TaskCompletionSource();

        var primera = HacerAsync(cual);
        var segunda = HacerAsync(cual);
        _clientes.Pendiente.SetResult();
        await Task.WhenAll(primera, segunda);

        _clientes.Cambios.ShouldBe(1);
    }

    [Fact]
    public async Task EliminarMientrasSeGuarda_NoHaceNada()
    {
        await AbrirAsync(creando: false);
        _clientes.Pendiente = new TaskCompletionSource();

        var guardar = HacerAsync("editar");
        await HacerAsync("eliminar").WaitAsync(Limite, TestContext.Current.CancellationToken);
        _clientes.Pendiente.SetResult();
        await guardar;

        _clientes.Eliminado.ShouldBeNull();
    }

    [Theory]
    [InlineData("crear", "Cliente creado.")]
    [InlineData("editar", "Datos del cliente guardados.")]
    [InlineData("eliminar", "Cliente eliminado.")]
    public async Task SiFallaLaLecturaDespues_AvisaQueSeGuardoYNoSeRepite(string cual, string aviso)
    {
        await AbrirAsync(cual == "crear");
        var sueltos = new ErroresSueltos();
        var anterior = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(sueltos);
        try
        {
            _clientes.LecturasQueFallan = 1;
            var primera = HacerAsync(cual);
            var segunda = _editor.GuardarCommand.ExecuteAsync(null);
            var tercera = cual == "eliminar" ? _editor.EliminarCommand.ExecuteAsync(null) : Task.CompletedTask;
            Task.WhenAll(primera, segunda, tercera).IsCompletedSuccessfully.ShouldBeTrue();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(anterior);
        }

        sueltos.Errores.ShouldHaveSingleItem().Message.ShouldBe("No se pudo leer la lista.");
        _clientes.Cambios.ShouldBe(1);
        _editor.Aviso.Mensaje.ShouldBe(aviso);
        _editor.Aviso.Severidad.ShouldBe(InfoBarSeverity.Success);
        _editor.Aviso.EstaVisible.ShouldBeTrue();
    }

    [Fact]
    public async Task EscribirMientrasSeGuarda_NoSePierde()
    {
        await AbrirAsync(creando: false);
        _clientes.Pendiente = new TaskCompletionSource();

        var guardar = HacerAsync("editar");
        _editor.Contacto = "311";
        _clientes.Pendiente.SetResult();
        await guardar;

        _editor.Titulo.ShouldBe("Laura Gómez");
        _editor.Contacto.ShouldBe("311");

        await _editor.GuardarCommand.ExecuteAsync(null);
        _clientes.Editado.ShouldBe((Laura, "Laura Gómez", "311"));
    }

    [Fact]
    public async Task Cerrar_DejaElPanelVacio()
    {
        await AbrirAsync(creando: false);

        _editor.CerrarCommand.Execute(null);

        _editor.EstaAbierto.ShouldBeFalse();
        _editor.Cliente.ShouldBeNull();
        _editor.Historial.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(0, "Sin compras")]
    [InlineData(1, "1 compra por $ 120.000")]
    [InlineData(2, "2 compras por $ 120.000")]
    public async Task Resumen_DiceCuantoHaComprado(int compras, string esperado)
    {
        await _editor.MostrarAsync(TarjetaDeCliente.De(Cliente(Laura, "Laura", compras: compras), Hoy));

        _editor.Resumen.ShouldBe(esperado);
    }

    [Fact]
    public async Task Compra_TambienSeDiceEnVozAlta()
    {
        await AbrirAsync(creando: false);

        _editor.Historial[0].Lectura.ShouldBe("Venta N° 9, 2 dic., Libreta, $ 80.000, debe");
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

    private Task HacerAsync(string accion)
    {
        if (accion == "eliminar")
        {
            return _editor.EliminarCommand.ExecuteAsync(null);
        }

        _editor.Nombre = accion == "crear" ? "Marta" : "Laura Gómez";
        return _editor.GuardarCommand.ExecuteAsync(null);
    }

    private void ElAfectado(string accion)
    {
        _clientes.Cambios.ShouldBe(1);
        _clientes.Creado.ShouldBe(accion == "crear" ? ("Marta", string.Empty) : null);
        _clientes.Editado.ShouldBe(accion == "editar" ? (Laura, "Laura Gómez", "300") : null);
        _clientes.Eliminado.ShouldBe(accion == "eliminar" ? Laura : null);
    }
}
