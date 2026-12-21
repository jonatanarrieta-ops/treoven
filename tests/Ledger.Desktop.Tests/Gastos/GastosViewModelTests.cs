using System.Globalization;
using Ledger.Application.Gastos;
using Ledger.Application.Productos;
using Ledger.Desktop.Common;
using Ledger.Desktop.Gastos;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Domain.Common;
using Ledger.Domain.Gastos;

namespace Ledger.Desktop.Tests.Gastos;

public sealed class GastosViewModelTests
{
    private static readonly Guid Bolsas = Guid.CreateVersion7();
    private static readonly Guid Arriendo = Guid.CreateVersion7();

    private readonly GastosFalsos _servicio = new();
    private readonly DialogosFalsos _dialogos = new();
    private readonly GastosViewModel _vm;

    public GastosViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _vm = new GastosViewModel(_servicio, _dialogos, new RelojFijo(new DateTime(2026, 12, 15)));
    }

    [Fact]
    public async Task Cargar_BuscaEsteMesYMuestraTotales()
    {
        await _vm.CargarAsync();

        _servicio.UltimoFiltro.ShouldBe(new FiltroGastos(string.Empty, null, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)));
        _vm.Total.ShouldBe("$ 920.000");
        _vm.TotalFijos.ShouldBe("$ 895.000");
        _vm.TotalVariables.ShouldBe("$ 25.000");
        _vm.Conceptos.ShouldBe(["Arriendo", "Bolsas"]);
        _vm.TextoCopiar.ShouldBe("Copiar fijos de noviembre");
        _vm.Fecha.ShouldBe(new DateTime(2026, 12, 15));
        _vm.EsFijo.ShouldBeTrue();
    }

    [Fact]
    public async Task Guardar_Nuevo_EnviaLosDatosYLimpia()
    {
        await _vm.CargarAsync();
        _vm.EsFijo = false;
        _vm.Concepto = "Stickers";
        _vm.Valor = "12.500";
        _vm.Proveedor = "Imprenta";

        await _vm.GuardarCommand.ExecuteAsync(null);

        _servicio.Creado.ShouldBe(new GastoEditado(
            TipoGasto.Variable, "Stickers", new DateOnly(2026, 12, 15), 12_500m, "Imprenta", string.Empty, string.Empty));
        _vm.Aviso.Mensaje.ShouldBe("Gasto registrado: Stickers por $ 12.500.");
        _vm.Concepto.ShouldBeEmpty();
        _vm.EsFijo.ShouldBeTrue();
    }

    [Fact]
    public async Task Guardar_ValorInvalido_Avisa()
    {
        await _vm.CargarAsync();
        _vm.Concepto = "Luz";
        _vm.Valor = "abc";

        await _vm.GuardarCommand.ExecuteAsync(null);

        _vm.Aviso.Mensaje.ShouldBe("Escriba el valor del gasto, por ejemplo 95.000.");
        _servicio.Creado.ShouldBeNull();
    }

    [Fact]
    public async Task ElegirGasto_LoCargaEnElFormularioYGuardarLoCorrige()
    {
        await _vm.CargarAsync();

        _vm.GastoSeleccionado = _vm.Gastos[0];

        _vm.TituloFormulario.ShouldBe("Corregir gasto");
        _vm.EsFijo.ShouldBeFalse();
        _vm.Concepto.ShouldBe("Bolsas");
        _vm.Valor.ShouldBe("25.000");
        _vm.Proveedor.ShouldBe("Bolsas El Puerto");

        _vm.Valor = "27.000";
        await _vm.GuardarCommand.ExecuteAsync(null);

        _servicio.Editado!.Value.Id.ShouldBe(Bolsas);
        _servicio.Editado!.Value.Datos.Valor.ShouldBe(27_000m);
        _vm.Aviso.Mensaje.ShouldBe("Gasto corregido.");
    }

    [Fact]
    public async Task Eliminar_ConfirmaYElimina()
    {
        await _vm.CargarAsync();
        _vm.GastoSeleccionado = _vm.Gastos[0];

        await _vm.EliminarCommand.ExecuteAsync(null);

        _dialogos.UltimoMensaje!.ShouldContain("Bolsas");
        _servicio.Eliminado.ShouldBe(Bolsas);
    }

    [Fact]
    public async Task CopiarFijos_InformaCuantosOElMotivo()
    {
        await _vm.CargarAsync();
        _vm.PeriodoSeleccionado = _vm.OpcionesDePeriodo.Single(p => p.Periodo == Periodo.MesAnterior);

        await _vm.CopiarFijosCommand.ExecuteAsync(null);

        _vm.Aviso.Mensaje.ShouldBe("Se copiaron 2 gastos fijos. Revise los valores por si cambiaron este mes.");
        _vm.PeriodoSeleccionado!.Periodo.ShouldBe(Periodo.EsteMes);

        _servicio.ErrorAlCopiar = "Los gastos fijos de noviembre ya están copiados en este mes.";
        await _vm.CopiarFijosCommand.ExecuteAsync(null);

        _vm.Aviso.Mensaje.ShouldBe(_servicio.ErrorAlCopiar);
    }

    [Fact]
    public async Task RecargarLaLista_MientrasSeCorrige_NoBorraLoEscrito()
    {
        TablaSimulada.Conectar(_vm.Gastos, () => _vm.GastoSeleccionado = null);
        await _vm.CargarAsync();
        _vm.GastoSeleccionado = _vm.Gastos[0];
        _vm.Valor = "27.000";

        _vm.TipoSeleccionado = _vm.Tipos[1];

        _vm.GastoSeleccionado!.Id.ShouldBe(Bolsas);
        _vm.Valor.ShouldBe("27.000");
    }

    [Fact]
    public async Task GastoQueSaleDelFiltro_LimpiaElFormulario()
    {
        await _vm.CargarAsync();
        _vm.GastoSeleccionado = _vm.Gastos[0];
        _servicio.SinResultados = true;

        _vm.TipoSeleccionado = _vm.Tipos[1];

        _vm.GastoSeleccionado.ShouldBeNull();
        _vm.Concepto.ShouldBeEmpty();
        _vm.TituloFormulario.ShouldNotBe("Corregir gasto");
    }

    private sealed class GastosFalsos : IServicioDeGastos
    {
        public FiltroGastos? UltimoFiltro { get; private set; }

        public GastoEditado? Creado { get; private set; }

        public (Guid Id, GastoEditado Datos)? Editado { get; private set; }

        public Guid? Eliminado { get; private set; }

        public string? ErrorAlCopiar { get; set; }

        public bool SinResultados { get; set; }

        public Task<ResultadoDeGastos> BuscarAsync(FiltroGastos filtro, CancellationToken cancellationToken = default)
        {
            UltimoFiltro = filtro;
            if (SinResultados)
            {
                return Task.FromResult(new ResultadoDeGastos([], 0m, 0m));
            }

            return Task.FromResult(new ResultadoDeGastos(
            [
                new GastoResumen(Bolsas, TipoGasto.Variable, "Bolsas", new DateOnly(2026, 12, 7), 25_000m, "Bolsas El Puerto", null, null),
                new GastoResumen(Arriendo, TipoGasto.Fijo, "Arriendo", new DateOnly(2026, 12, 1), 895_000m, null, null, null),
            ], 895_000m, 25_000m));
        }

        public Task<IReadOnlyList<string>> ListarConceptosAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<string>>(["Arriendo", "Bolsas"]);

        public Task<IReadOnlyList<OpcionDeLista>> ListarProveedoresAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OpcionDeLista>>([new(Guid.CreateVersion7(), "Bolsas El Puerto")]);

        public Task<Resultado<Guid>> CrearAsync(GastoEditado datos, CancellationToken cancellationToken = default)
        {
            Creado = datos;
            return Task.FromResult(Resultado.Exito(Guid.CreateVersion7()));
        }

        public Task<Resultado> EditarAsync(Guid id, GastoEditado datos, CancellationToken cancellationToken = default)
        {
            Editado = (id, datos);
            return Task.FromResult(Resultado.Exito());
        }

        public Task<Resultado> EliminarAsync(Guid id, CancellationToken cancellationToken = default)
        {
            Eliminado = id;
            return Task.FromResult(Resultado.Exito());
        }

        public Task<Resultado<int>> CopiarFijosDelMesAnteriorAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(ErrorAlCopiar is null ? Resultado.Exito(2) : Resultado.Fallo<int>(ErrorAlCopiar));
    }

    private sealed class RelojFijo(DateTime ahora) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => new(ahora, TimeSpan.Zero);
    }
}
