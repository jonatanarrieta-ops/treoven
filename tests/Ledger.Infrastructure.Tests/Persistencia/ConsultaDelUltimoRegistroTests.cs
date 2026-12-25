using Ledger.Domain.Caja;
using Ledger.Domain.Common;
using Ledger.Domain.Gastos;
using Ledger.Domain.Productos;
using Ledger.Domain.Ventas;
using Ledger.Infrastructure.Persistencia.Configuraciones;
using Ledger.Infrastructure.Persistencia.Repositorios;

namespace Ledger.Infrastructure.Tests.Persistencia;

public sealed class ConsultaDelUltimoRegistroTests : IAsyncLifetime
{
    private static readonly DateTime Ahora = new(2026, 12, 15, 10, 20, 30);

    private BaseDeDatosEnMemoria _baseDeDatos = null!;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();

    public ValueTask DisposeAsync() => _baseDeDatos.DisposeAsync();

    [Fact]
    public async Task SinNada_EsNulo() => (await LeerAsync()).ShouldBeNull();

    [Fact]
    public async Task UnGasto_CuentaCuandoSeAnotoYNoLaFechaQueLePusieron()
    {
        await GuardarAsync(Gasto(new DateOnly(2027, 6, 30), Ahora));

        (await LeerAsync()).ShouldBe(Ahora);
    }

    [Fact]
    public async Task ElStockLaCajaYLosAbonos_TambienCuentan()
    {
        var producto = Producto.Crear(
            new DatosDeProducto("LIB-01", "Libreta", null, Money.De(15_000m), Money.De(50_000m), null), Ahora).Valor;
        await GuardarAsync(producto, producto.RegistrarStockInicial(10, Ahora).Valor);
        (await LeerAsync()).ShouldBe(Ahora);

        await GuardarAsync(CajaDiaria.Abrir(Money.Cero, Ahora.AddHours(1)).Valor);
        (await LeerAsync()).ShouldBe(Ahora.AddHours(1));

        var venta = Venta.Registrar(
            new DatosDeVenta(
                null, CatalogosIniciales.Tienda, CondicionDePago.Contado, null, FormasDePrueba.Efectivo, Money.Cero,
                [new LineaDeVenta(producto, 1, Money.De(50_000m))]),
            Ahora.AddHours(2)).Valor.Venta;
        venta.AsignarNumero(1);
        await GuardarAsync(venta);
        (await LeerAsync()).ShouldBe(Ahora.AddHours(2));
    }

    // Lo que se anotó una vez con la fecha adelantada no debe hacer dudar de la fecha durante años.
    [Fact]
    public async Task ConElRelojYaCorregido_CuentaLoUltimoQueSeAnotoYNoLaFechaMayor()
    {
        await GuardarAsync(Gasto(new DateOnly(2030, 1, 1), Ahora.AddYears(4)));
        (await LeerAsync()).ShouldBe(Ahora.AddYears(4));

        await GuardarAsync(Gasto(new DateOnly(2026, 12, 15), Ahora));

        (await LeerAsync()).ShouldBe(Ahora);
    }

    private static Gasto Gasto(DateOnly fecha, DateTime registrado) => Domain.Gastos.Gasto.Crear(
        new DatosDeGasto(TipoGasto.Fijo, "Arriendo", fecha, Money.De(800_000m), null, null, DeCaja: false), registrado).Valor;

    private Task<DateTime?> LeerAsync() =>
        new ConsultaDelUltimoRegistro(_baseDeDatos.ComoFabrica()).LeerAsync(Cancelacion);

    private async Task GuardarAsync(params object[] entidades)
    {
        await using var contexto = _baseDeDatos.NuevoContexto();
        contexto.AddRange(entidades);
        await contexto.SaveChangesAsync(Cancelacion);
    }
}
