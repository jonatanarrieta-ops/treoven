using Ledger.Application.Gastos;
using Ledger.Domain.Gastos;
using Ledger.Infrastructure.Persistencia.Repositorios;

namespace Ledger.Infrastructure.Tests.Persistencia;

public sealed class GastosTests : IAsyncLifetime
{
    private BaseDeDatosEnMemoria _baseDeDatos = null!;
    private ServicioDeGastos _gastos = null!;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        _gastos = new ServicioDeGastos(new GastoRepository(_baseDeDatos.ComoFabrica()), new RelojFijo(new DateTime(2026, 12, 15)));
    }

    public ValueTask DisposeAsync() => _baseDeDatos.DisposeAsync();

    private static GastoEditado Gasto(
        string concepto, decimal valor, DateOnly fecha, TipoGasto tipo = TipoGasto.Fijo, string? proveedor = null, string? contacto = null) =>
        new(tipo, concepto, fecha, valor, proveedor, contacto, null);

    [Fact]
    public async Task Buscar_FiltraYSumaFijosYVariablesDelPeriodo()
    {
        await _gastos.CrearAsync(Gasto("Arriendo", 800_000m, new DateOnly(2026, 12, 1)), Cancelacion);
        await _gastos.CrearAsync(Gasto("Luz", 95_000m, new DateOnly(2026, 12, 5)), Cancelacion);
        await _gastos.CrearAsync(Gasto("Bolsas", 25_000m, new DateOnly(2026, 12, 7), TipoGasto.Variable, "Bolsas El Puerto"), Cancelacion);
        await _gastos.CrearAsync(Gasto("Arriendo", 800_000m, new DateOnly(2026, 11, 1)), Cancelacion);

        var diciembre = await _gastos.BuscarAsync(
            new FiltroGastos(Desde: new DateOnly(2026, 12, 1), Hasta: new DateOnly(2026, 12, 31)), Cancelacion);

        diciembre.Gastos.Select(g => g.Concepto).ShouldBe(["Bolsas", "Luz", "Arriendo"]);
        diciembre.TotalFijos.ShouldBe(895_000m);
        diciembre.TotalVariables.ShouldBe(25_000m);
        diciembre.Gastos[0].Proveedor.ShouldBe("Bolsas El Puerto");

        var soloVariables = await _gastos.BuscarAsync(
            new FiltroGastos(Tipo: TipoGasto.Variable, Desde: new DateOnly(2026, 12, 1)), Cancelacion);
        soloVariables.Gastos.Single().Concepto.ShouldBe("Bolsas");
        soloVariables.Total.ShouldBe(920_000m);
        (await _gastos.BuscarAsync(new FiltroGastos("puerto"), Cancelacion)).Gastos.Single().Concepto.ShouldBe("Bolsas");
        (await _gastos.ListarConceptosAsync(Cancelacion)).ShouldBe(["Arriendo", "Bolsas", "Luz"]);
    }

    [Fact]
    public async Task Proveedor_SeCompartePorNombreYActualizaElContacto()
    {
        await _gastos.CrearAsync(Gasto("Bolsas", 25_000m, new DateOnly(2026, 12, 1), TipoGasto.Variable, "Bolsas El Puerto"), Cancelacion);

        await _gastos.CrearAsync(Gasto("Stickers", 12_000m, new DateOnly(2026, 12, 2), TipoGasto.Variable, " bolsas el puerto ", "3001234567"), Cancelacion);

        var proveedores = await _gastos.ListarProveedoresAsync(Cancelacion);
        proveedores.Single().Nombre.ShouldBe("Bolsas El Puerto");
        var resultado = await _gastos.BuscarAsync(new FiltroGastos(), Cancelacion);
        resultado.Gastos.ShouldAllBe(g => g.Contacto == "3001234567");
    }

    [Fact]
    public async Task EditarYEliminar()
    {
        Guid id = (await _gastos.CrearAsync(Gasto("Luz", 95_000m, new DateOnly(2026, 12, 5)), Cancelacion)).Valor;

        (await _gastos.EditarAsync(id, Gasto("Luz y agua", 120_000m, new DateOnly(2026, 12, 6)), Cancelacion)).EsExitoso.ShouldBeTrue();
        (await _gastos.EditarAsync(id, Gasto("Luz", -1m, new DateOnly(2026, 12, 6)), Cancelacion)).Error!.ShouldContain("mayor que cero");

        var gasto = (await _gastos.BuscarAsync(new FiltroGastos(), Cancelacion)).Gastos.Single();
        gasto.ShouldSatisfyAllConditions(
            g => g.Concepto.ShouldBe("Luz y agua"),
            g => g.Valor.ShouldBe(120_000m),
            g => g.Fecha.ShouldBe(new DateOnly(2026, 12, 6)));

        (await _gastos.EliminarAsync(id, Cancelacion)).EsExitoso.ShouldBeTrue();
        (await _gastos.BuscarAsync(new FiltroGastos(), Cancelacion)).Gastos.ShouldBeEmpty();
    }

    [Fact]
    public async Task CopiarFijos_TraeLosDelMesAnteriorSinDuplicar()
    {
        await _gastos.CrearAsync(Gasto("Arriendo", 800_000m, new DateOnly(2026, 11, 30), proveedor: "Inmobiliaria"), Cancelacion);
        await _gastos.CrearAsync(Gasto("Luz", 95_000m, new DateOnly(2026, 11, 10)), Cancelacion);
        await _gastos.CrearAsync(Gasto("Bolsas", 25_000m, new DateOnly(2026, 11, 12), TipoGasto.Variable), Cancelacion);
        await _gastos.CrearAsync(Gasto("luz", 99_000m, new DateOnly(2026, 12, 9)), Cancelacion);

        var copia = await _gastos.CopiarFijosDelMesAnteriorAsync(Cancelacion);

        copia.Valor.ShouldBe(1);
        var diciembre = await _gastos.BuscarAsync(
            new FiltroGastos(Desde: new DateOnly(2026, 12, 1), Hasta: new DateOnly(2026, 12, 31)), Cancelacion);
        var arriendo = diciembre.Gastos.Single(g => g.Concepto == "Arriendo");
        arriendo.Fecha.ShouldBe(new DateOnly(2026, 12, 30));
        arriendo.Proveedor.ShouldBe("Inmobiliaria");
        (await _gastos.CopiarFijosDelMesAnteriorAsync(Cancelacion)).Error
            .ShouldBe("Los gastos fijos de noviembre ya están copiados en este mes.");
    }

    [Fact]
    public async Task CopiarFijos_SinFijosEnElMesAnterior_Avisa() =>
        (await _gastos.CopiarFijosDelMesAnteriorAsync(Cancelacion)).Error.ShouldBe("No hay gastos fijos en noviembre para copiar.");

    private sealed class RelojFijo(DateTime ahora) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => new(ahora, TimeSpan.Zero);
    }
}
