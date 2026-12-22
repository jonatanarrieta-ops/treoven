using Ledger.Application.Gastos;
using Ledger.Application.Productos;
using Ledger.Domain.Common;
using Ledger.Domain.Compras;
using Ledger.Domain.Gastos;

namespace Ledger.Application.Tests.Gastos;

// Lo que se guarda de un gasto y los fijos que faltan: los del mes pasado cuyo concepto no está en este.
public sealed class ServicioDeGastosTests
{
    private readonly GastosEnMemoria _repositorio = new();

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CrearYEditar_GuardanCuandoSeRegistroYSiSalioDeLaCaja()
    {
        var datos = new GastoEditado(TipoGasto.Variable, "Bolsas", new(2026, 12, 10), 25_000m, null, null, DeCaja: true);

        Guid id = (await Servicio(new(2026, 12, 15)).CrearAsync(datos, Cancelacion)).Valor;

        var gasto = _repositorio.Gastos.ShouldHaveSingleItem();
        gasto.Registrado.ShouldBe(new DateTime(2026, 12, 15, 9, 0, 0));
        gasto.DeCaja.ShouldBeTrue();

        (await Servicio(new(2026, 12, 16)).EditarAsync(id, datos with { DeCaja = false }, Cancelacion)).EsExitoso.ShouldBeTrue();

        gasto.Registrado.ShouldBe(new DateTime(2026, 12, 15, 9, 0, 0));
        gasto.DeCaja.ShouldBeFalse();
    }

    [Fact]
    public async Task Faltan_LosFijosDelMesPasadoQueNoEstanEnEste()
    {
        Guardar("Arriendo", 900_000m, new(2026, 11, 30), proveedor: "Inmobiliaria Centro", nota: "Local 12");
        Guardar("Agua", 62_000m, new(2026, 11, 14));
        Guardar("Luz", 130_000m, new(2026, 11, 9));
        Guardar("Bolsas", 25_000m, new(2026, 11, 12), TipoGasto.Variable);
        Guardar("Seguro", 80_000m, new(2026, 10, 31));
        Guardar("Luz", 135_000m, new(2026, 12, 9));

        (await FaltanAsync(new(2026, 12, 15))).ShouldBe(
        [
            new FijoQueFalta("Agua", new(2026, 12, 14), 62_000m, null, null),
            new FijoQueFalta("Arriendo", new(2026, 12, 30), 900_000m, "Inmobiliaria Centro", "Local 12"),
        ]);
    }

    [Theory]
    [InlineData("Teléfono e Internet", "TELEFONO E INTERNET")]
    [InlineData("Administracion", " administración ")]
    public async Task Faltan_ComparaSinTildesNiMayusculas(string elMesPasado, string esteMes)
    {
        Guardar(elMesPasado, 85_000m, new(2026, 11, 5));
        Guardar(esteMes, 85_000m, new(2026, 12, 5));

        (await FaltanAsync(new(2026, 12, 15))).ShouldBeEmpty();
    }

    // Ya se pagó, aunque se haya anotado en el otro grupo o para un día que no ha llegado.
    [Theory]
    [InlineData(TipoGasto.Variable, 5)]
    [InlineData(TipoGasto.Fijo, 31)]
    public async Task Faltan_NoCuentaElQueYaEstaEsteMes(TipoGasto tipo, int dia)
    {
        Guardar("Agua", 62_000m, new(2026, 11, 14));
        Guardar("Agua", 64_000m, new(2026, 12, dia), tipo);

        (await FaltanAsync(new(2026, 12, 15))).ShouldBeEmpty();
    }

    [Fact]
    public async Task Faltan_UnConceptoRepetido_SaleUnaVezConElMasReciente()
    {
        Guardar("Aseo", 40_000m, new(2026, 11, 3));
        Guardar("aseo", 45_000m, new(2026, 11, 24));
        Guardar("Aseo", 42_000m, new(2026, 11, 17));

        (await FaltanAsync(new(2026, 12, 15))).ShouldBe([new FijoQueFalta("aseo", new(2026, 12, 24), 45_000m, null, null)]);
    }

    [Fact]
    public async Task Faltan_SinFijosElMesPasado_EstaVacia()
    {
        Guardar("Bolsas", 25_000m, new(2026, 11, 12), TipoGasto.Variable);

        (await FaltanAsync(new(2026, 12, 15))).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("2026-12-31", "2027-01-15", "2027-01-31")]
    [InlineData("2027-01-31", "2027-02-01", "2027-02-28")]
    public async Task Faltan_CaenEnElMismoDiaOEnElUltimoDelMes(string pagado, string hoy, string esperada)
    {
        Guardar("Arriendo", 900_000m, DateOnly.Parse(pagado, null));

        (await FaltanAsync(DateOnly.Parse(hoy, null))).ShouldHaveSingleItem().Fecha.ShouldBe(DateOnly.Parse(esperada, null));
    }

    private void Guardar(
        string concepto, decimal valor, DateOnly fecha, TipoGasto tipo = TipoGasto.Fijo, string? proveedor = null, string? nota = null) =>
        _repositorio.Gastos.Add(Gasto.Crear(new DatosDeGasto(
            tipo, concepto, fecha, Money.De(valor), proveedor is null ? null : Proveedor.Crear(proveedor, null).Valor, nota, DeCaja: false),
            fecha.ToDateTime(TimeOnly.MinValue)).Valor);

    private Task<IReadOnlyList<FijoQueFalta>> FaltanAsync(DateOnly hoy) =>
        Servicio(hoy).ListarFijosQueFaltanAsync(Cancelacion);

    private ServicioDeGastos Servicio(DateOnly hoy) => new(_repositorio, new RelojFijo(hoy));

    private sealed class RelojFijo(DateOnly hoy) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => new(hoy.ToDateTime(new TimeOnly(9, 0)), TimeSpan.Zero);
    }

    private sealed class GastosEnMemoria : IGastoRepository
    {
        public List<Gasto> Gastos { get; } = [];

        public Task<IReadOnlyList<Gasto>> ListarAsync(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Gasto>>(
                [.. Gastos.Where(g => g.Fecha >= desde && g.Fecha <= hasta).OrderByDescending(g => g.Fecha).ThenByDescending(g => g.Id)]);

        public Task<ResultadoDeGastos> BuscarAsync(FiltroGastos filtro, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<string>> ListarConceptosAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<OpcionDeLista>> ListarProveedoresAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<Proveedor?> BuscarProveedorAsync(string nombreBusqueda, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<Gasto?> ObtenerAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Gastos.FirstOrDefault(g => g.Id == id));

        public Task AgregarAsync(Gasto gasto, CancellationToken cancellationToken)
        {
            Gastos.Add(gasto);
            return Task.CompletedTask;
        }

        public Task ActualizarAsync(Gasto gasto, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task EliminarAsync(Gasto gasto, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
