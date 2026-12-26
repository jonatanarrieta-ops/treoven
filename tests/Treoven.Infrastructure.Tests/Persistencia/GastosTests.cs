using Treoven.Application.Gastos;
using Treoven.Domain.Compras;
using Treoven.Domain.Gastos;
using Treoven.Infrastructure.Persistencia.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace Treoven.Infrastructure.Tests.Persistencia;

public sealed class GastosTests : IAsyncLifetime
{
    private static readonly DateTime Ahora = new(2026, 12, 15, 10, 20, 30);

    private BaseDeDatosEnMemoria _baseDeDatos = null!;
    private ServicioDeGastos _gastos = null!;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        _gastos = new ServicioDeGastos(new GastoRepository(_baseDeDatos.ComoFabrica()), new RelojFijo(Ahora));
    }

    public ValueTask DisposeAsync() => _baseDeDatos.DisposeAsync();

    private static GastoEditado Gasto(
        string concepto, decimal valor, DateOnly fecha, TipoGasto tipo = TipoGasto.Fijo, string? proveedor = null) =>
        new(tipo, concepto, fecha, valor, proveedor, null, DeCaja: false);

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

        diciembre.Total.ShouldBe(920_000m);

        (await _gastos.BuscarAsync(new FiltroGastos("puerto"), Cancelacion)).Gastos.Single().Concepto.ShouldBe("Bolsas");
        (await _gastos.ListarConceptosAsync(Cancelacion)).ShouldBe(["Arriendo", "Bolsas", "Luz"]);
    }

    [Fact]
    public async Task Proveedor_SeCompartePorNombre()
    {
        await _gastos.CrearAsync(Gasto("Bolsas", 25_000m, new DateOnly(2026, 12, 1), TipoGasto.Variable, "Bolsas El Puerto"), Cancelacion);

        await _gastos.CrearAsync(Gasto("Stickers", 12_000m, new DateOnly(2026, 12, 2), TipoGasto.Variable, " bolsas el puerto "), Cancelacion);

        (await _gastos.ListarProveedoresAsync(Cancelacion)).Single().Nombre.ShouldBe("Bolsas El Puerto");
    }

    // El contacto ya no se escribe en Gastos, pero lo pudo dejar una compra.
    [Fact]
    public async Task RegistrarYCorregir_NoBorranElContactoDelProveedor()
    {
        await using (var contexto = _baseDeDatos.NuevoContexto())
        {
            contexto.Proveedores.Add(Proveedor.Crear("Empaques Rueda", "300 555 0142").Valor);
            await contexto.SaveChangesAsync(Cancelacion);
        }

        var bolsas = Gasto("Bolsas", 25_000m, new DateOnly(2026, 12, 1), TipoGasto.Variable, "empaques rueda");
        Guid id = (await _gastos.CrearAsync(bolsas, Cancelacion)).Valor;
        (await ContactoAsync()).ShouldBe("300 555 0142");

        (await _gastos.EditarAsync(id, bolsas with { Valor = 27_000m }, Cancelacion)).EsExitoso.ShouldBeTrue();
        (await ContactoAsync()).ShouldBe("300 555 0142");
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
    public async Task DeCajaYElMomentoDeRegistro_SeGuardan()
    {
        var bolsas = Gasto("Bolsas", 25_000m, new DateOnly(2026, 12, 10), TipoGasto.Variable);
        Guid id = (await _gastos.CrearAsync(bolsas with { DeCaja = true }, Cancelacion)).Valor;

        (await _gastos.BuscarAsync(new FiltroGastos(), Cancelacion)).Gastos.Single().DeCaja.ShouldBeTrue();

        (await _gastos.EditarAsync(id, bolsas, Cancelacion)).EsExitoso.ShouldBeTrue();

        (await _gastos.BuscarAsync(new FiltroGastos(), Cancelacion)).Gastos.Single().DeCaja.ShouldBeFalse();
        await using var contexto = _baseDeDatos.NuevoContexto();
        (await contexto.Gastos.SingleAsync(Cancelacion)).Registrado.ShouldBe(Ahora);
    }

    [Fact]
    public async Task Buscar_DiceCuandoSeRegistroCadaUno()
    {
        await _gastos.CrearAsync(Gasto("Bolsas", 25_000m, new DateOnly(2026, 12, 1), TipoGasto.Variable), Cancelacion);

        (await _gastos.BuscarAsync(new FiltroGastos(), Cancelacion)).Gastos.Single().Registrado.ShouldBe(Ahora);
    }

    [Fact]
    public async Task FijosQueFaltan_LlevanSuProveedorYSuNota()
    {
        await _gastos.CrearAsync(
            Gasto("Arriendo", 800_000m, new DateOnly(2026, 11, 30), proveedor: "Inmobiliaria") with { Nota = "Local 12" }, Cancelacion);
        await _gastos.CrearAsync(Gasto("Luz", 95_000m, new DateOnly(2026, 11, 10)), Cancelacion);
        await _gastos.CrearAsync(Gasto("luz", 99_000m, new DateOnly(2026, 12, 9)), Cancelacion);

        (await _gastos.ListarFijosQueFaltanAsync(Cancelacion)).ShouldBe(
            [new FijoQueFalta("Arriendo", new DateOnly(2026, 12, 30), 800_000m, "Inmobiliaria", "Local 12")]);
    }

    private async Task<string?> ContactoAsync()
    {
        await using var contexto = _baseDeDatos.NuevoContexto();
        return (await contexto.Proveedores.SingleAsync(Cancelacion)).Contacto;
    }

    private sealed class RelojFijo(DateTime ahora) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => new(ahora, TimeSpan.Zero);
    }
}
