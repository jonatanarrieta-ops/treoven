using System.Globalization;
using Ledger.Application.Ventas;
using Ledger.Desktop.Shell;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Ventas;
using Ledger.Desktop.Ventas.Lista;
using Ledger.Domain.Common;
using Ledger.Domain.Ventas;

namespace Ledger.Desktop.Tests.Ventas;

public sealed class ClientesViewModelTests
{
    private static readonly Guid Laura = Guid.CreateVersion7();
    private static readonly Guid Marta = Guid.CreateVersion7();
    private static readonly Guid VentaDeLaura = Guid.CreateVersion7();

    private readonly ClientesFalsos _clientes = new();
    private readonly HistorialFalso _historial = new();
    private readonly DialogosFalsos _dialogos = new();
    private readonly NavegadorFalso _navegador = new();
    private readonly VentaPorAbrir _ventaPorAbrir = new();
    private readonly ClientesViewModel _vm;

    public ClientesViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _vm = new ClientesViewModel(_clientes, _historial, _dialogos, _navegador, _ventaPorAbrir);
    }

    [Fact]
    public async Task Cargar_MuestraSoloLosQueDebenYElTotalPorCobrar()
    {
        await _vm.CargarAsync();

        _clientes.UltimoFiltro.ShouldBe(new FiltroClientes(string.Empty, true));
        _vm.Clientes.Single().Nombre.ShouldBe("Laura");
        _vm.PorCobrar.ShouldBe("$ 70.000");
        _vm.ClientesQueDeben.ShouldBe("1 cliente debe");
    }

    [Fact]
    public async Task ElegirCliente_CargaSusDatosYSuHistorial()
    {
        await _vm.CargarAsync();

        _vm.ClienteSeleccionado = _vm.Clientes[0];
        await Task.Yield();

        _vm.Nombre.ShouldBe("Laura");
        _vm.Contacto.ShouldBe("300");
        _vm.Debe.ShouldBe("$ 70.000");
        _vm.Resumen.ShouldBe("2 compras por $ 120.000");
        _historial.UltimoFiltro!.ClienteId.ShouldBe(Laura);
        _vm.Historial.Count.ShouldBe(1);
    }

    [Fact]
    public async Task AbrirVenta_PideLaVentaYNavegaAVentas()
    {
        await _vm.CargarAsync();
        _vm.ClienteSeleccionado = _vm.Clientes[0];
        await Task.Yield();

        _vm.AbrirVentaCommand.Execute(_vm.Historial[0]);

        _navegador.Pagina.ShouldBe(typeof(VentasPage));
        _ventaPorAbrir.Tomar().ShouldBe(new VentaElegida(VentaDeLaura, 9));
        _ventaPorAbrir.Tomar().ShouldBeNull();
    }

    [Fact]
    public async Task NuevoCliente_QueNoDebe_QuitaElFiltroYLoMuestra()
    {
        await _vm.CargarAsync();
        _vm.NuevoClienteCommand.Execute(null);
        _vm.Nombre = "Marta";

        await _vm.GuardarCommand.ExecuteAsync(null);

        _clientes.Creado.ShouldBe(("Marta", string.Empty));
        _vm.SoloQueDeben.ShouldBeFalse();
        _vm.ClienteSeleccionado!.Nombre.ShouldBe("Marta");
        _vm.Aviso.Mensaje.ShouldBe("Cliente creado.");
    }

    [Fact]
    public async Task Guardar_ErrorDelServicio_SeMuestra()
    {
        await _vm.CargarAsync();
        _vm.ClienteSeleccionado = _vm.Clientes[0];
        await Task.Yield();
        _clientes.Error = "Ya existe un cliente llamado \"Marta\".";
        _vm.Nombre = "Marta";

        await _vm.GuardarCommand.ExecuteAsync(null);

        _vm.Aviso.Mensaje.ShouldBe(_clientes.Error);
    }

    [Fact]
    public async Task Eliminar_PideConfirmacion()
    {
        await _vm.CargarAsync();
        _vm.ClienteSeleccionado = _vm.Clientes[0];
        await Task.Yield();
        _dialogos.Confirmar = false;

        await _vm.EliminarCommand.ExecuteAsync(null);

        _clientes.Eliminado.ShouldBeNull();
        _dialogos.Preguntas.ShouldBe(1);
    }

    [Fact]
    public async Task Ventas_ConUnaVentaPedida_LaBuscaEnTodasLasFechasYLaElige()
    {
        var consulta = new HistorialFalso();
        var detalle = new DetalleVentaViewModel(consulta, new VentasSinUso(), new CobrosSinUso(), new ImagenesSinUso(), _dialogos, TimeProvider.System);
        _ventaPorAbrir.Pedir(VentaDeLaura, 9);
        var lista = new VentasViewModel(consulta, detalle, _ventaPorAbrir, new ImagenesSinUso(), TimeProvider.System);

        await lista.CargarAsync();

        consulta.UltimoFiltro!.ShouldSatisfyAllConditions(
            f => f.Texto.ShouldBe("#9"),
            f => f.Desde.ShouldBeNull(),
            f => f.Hasta.ShouldBeNull());
        lista.VentaSeleccionada!.Venta.Id.ShouldBe(VentaDeLaura);
    }

    [Fact]
    public async Task RecargarLaLista_MientrasSeEscribe_NoBorraLoEscrito()
    {
        TablaSimulada.Conectar(_vm.Clientes, () => _vm.ClienteSeleccionado = null);
        await _vm.CargarAsync();
        _vm.ClienteSeleccionado = _vm.Clientes[0];
        await Task.Yield();
        _vm.Nombre = "Laura Gómez";

        _vm.SoloQueDeben = false;
        await Task.Yield();

        _vm.ClienteSeleccionado!.Id.ShouldBe(Laura);
        _vm.Nombre.ShouldBe("Laura Gómez");
        _vm.Historial.Count.ShouldBe(1);
    }

    [Fact]
    public async Task GuardarDatos_ConLaTabla_DejaElClienteElegidoYAvisa()
    {
        TablaSimulada.Conectar(_vm.Clientes, () => _vm.ClienteSeleccionado = null);
        await _vm.CargarAsync();
        _vm.ClienteSeleccionado = _vm.Clientes[0];
        await Task.Yield();

        await _vm.GuardarCommand.ExecuteAsync(null);

        _vm.ClienteSeleccionado!.Id.ShouldBe(Laura);
        _vm.Aviso.Mensaje.ShouldBe("Datos del cliente guardados.");
    }

    private sealed class ClientesFalsos : IServicioDeClientes
    {
        private readonly List<ClienteConSaldo> _todos =
        [
            new(Laura, "Laura", "300", new DateTime(2026, 11, 1), 2, 120_000m, new DateTime(2026, 12, 2),
                new DeudaDeCliente(70_000m, 80_000m, 3, null, null)),
        ];

        public FiltroClientes? UltimoFiltro { get; private set; }

        public (string?, string?)? Creado { get; private set; }

        public Guid? Eliminado { get; private set; }

        public string? Error { get; set; }

        public Task<ResultadoDeClientes> BuscarAsync(FiltroClientes filtro, CancellationToken cancellationToken = default)
        {
            UltimoFiltro = filtro;
            var lista = filtro.SoloQueDeben ? _todos.Where(c => c.Deuda is not null).ToList() : _todos;
            return Task.FromResult(new ResultadoDeClientes(lista, 70_000m, 1, 0));
        }

        public Task<Resultado<Guid>> CrearAsync(string? nombre, string? contacto, CancellationToken cancellationToken = default)
        {
            Creado = (nombre, contacto);
            _todos.Add(new ClienteConSaldo(Marta, nombre!, null, new DateTime(2026, 12, 3), 0, 0m, null, null));
            return Task.FromResult(Resultado.Exito(Marta));
        }

        public Task<Resultado> EditarAsync(Guid id, string? nombre, string? contacto, CancellationToken cancellationToken = default) =>
            Task.FromResult(Error is null ? Resultado.Exito() : Resultado.Fallo(Error));

        public Task<Resultado> EliminarAsync(Guid id, CancellationToken cancellationToken = default)
        {
            Eliminado = id;
            return Task.FromResult(Resultado.Exito());
        }
    }

    private sealed class HistorialFalso : IServicioDeConsultaDeVentas
    {
        public FiltroVentas? UltimoFiltro { get; private set; }

        public Task<ResultadoDeVentas> BuscarAsync(FiltroVentas filtro, CancellationToken cancellationToken = default)
        {
            UltimoFiltro = filtro;
            return Task.FromResult(new ResultadoDeVentas(
                [new VentaResumen(VentaDeLaura, 9, new DateTime(2026, 12, 2), "Laura", "Tienda física", CondicionDePago.Credito,
                    "Libreta", 80_000m, 0m, 70_000m, false, [])],
                80_000m, 70_000m, 1));
        }

        public Task<VentaDetalle?> ObtenerDetalleAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<VentaDetalle?>(null);
    }

    private sealed class NavegadorFalso : INavegador
    {
        public Type? Pagina { get; private set; }

        public void IrA(Type pagina) => Pagina = pagina;
    }

    private sealed class VentasSinUso : IServicioDeVentas
    {
        public Task<OpcionesDeVenta> ObtenerOpcionesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new OpcionesDeVenta([], [], []));

        public Task<Resultado<VentaRegistrada>> RegistrarAsync(NuevaVenta datos, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<Resultado> AnularAsync(Guid id, string? motivo, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<Resultado> CorregirComisionAsync(Guid id, decimal? porcentaje, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<Resultado> EditarAsync(Guid id, DatosDeVentaEditados datos, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class CobrosSinUso : IServicioDeCobros
    {
        public Task<Resultado> RegistrarAbonoAsync(Guid ventaId, decimal monto, Guid metodoPagoId, DateOnly fecha, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<Resultado> SaldarAsync(Guid ventaId, Guid metodoPagoId, DateOnly fecha, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<Resultado> AnularAbonoAsync(Guid ventaId, Guid pagoId, string? motivo, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class ImagenesSinUso : Ledger.Application.Productos.IAlmacenDeImagenes
    {
        public Task<Resultado<string>> GuardarAsync(string rutaOrigen, CancellationToken cancellationToken) => throw new NotSupportedException();

        public void Eliminar(string imagenId) => throw new NotSupportedException();

        public string RutaDetalle(string imagenId) => imagenId;

        public string RutaMiniatura(string imagenId) => imagenId;
    }
}
