using Ivranoq.Domain.Caja;
using Ivranoq.Domain.Common;
using Ivranoq.Domain.Gastos;
using Ivranoq.Domain.Productos;
using Ivranoq.Domain.Ventas;
using Ivranoq.Infrastructure.Persistencia.Configuraciones;
using Ivranoq.Infrastructure.Persistencia.Repositorios;

namespace Ivranoq.Infrastructure.Tests.Persistencia;

public sealed class ConsultaDelUltimoRegistroTests : IAsyncLifetime
{
    private static readonly DateTime Ahora = new(2026, 12, 15, 10, 20, 30);

    private readonly Producto _libreta = Producto.Crear(
        new DatosDeProducto("LIB-01", "Libreta", null, Money.De(15_000m), Money.De(50_000m), null), Ahora).Valor;

    private BaseDeDatosEnMemoria _baseDeDatos = null!;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();

    public ValueTask DisposeAsync() => _baseDeDatos.DisposeAsync();

    [Fact]
    public async Task SinNada_EsNulo() => (await LeerAsync()).ShouldBeNull();

    [Fact]
    public async Task ElStockYLosPagos_Cuentan()
    {
        await GuardarAsync(_libreta, _libreta.RegistrarStockInicial(10, Ahora).Valor);
        (await LeerAsync()).ShouldBe(Ahora);

        // Sin sus movimientos, para que lo último sea el pago.
        await GuardarEnLaLibretaAsync(Venta(1, Ahora.AddHours(2))[..1]);
        (await LeerAsync()).ShouldBe(Ahora.AddHours(2));
    }

    // Una fecha adelantada no debe hacer dudar durante años: con el reloj corregido, la siguiente venta la tapa.
    [Fact]
    public async Task ConElRelojYaCorregido_BastaUnaVentaParaDejarDeDudar()
    {
        var adelantado = Ahora.AddYears(4);
        await GuardarAsync(
            _libreta,
            _libreta.RegistrarStockInicial(10, adelantado).Valor,
            CajaDiaria.Abrir(Money.Cero, adelantado).Valor,
            Gasto.Crear(
                new DatosDeGasto(
                    TipoGasto.Fijo, "Arriendo", DateOnly.FromDateTime(adelantado), Money.De(800_000m), null, null, DeCaja: false),
                adelantado).Valor);
        await GuardarEnLaLibretaAsync(Venta(1, adelantado));
        (await LeerAsync()).ShouldBe(adelantado);

        await GuardarEnLaLibretaAsync(Venta(2, Ahora));

        (await LeerAsync()).ShouldBe(Ahora);
    }

    private object[] Venta(int numero, DateTime ahora)
    {
        var (venta, movimientos) = Domain.Ventas.Venta.Registrar(
            new DatosDeVenta(
                null, CatalogosIniciales.Tienda, CondicionDePago.Contado, null, FormasDePrueba.Efectivo, Money.Cero,
                [new LineaDeVenta(_libreta, 1, Money.De(50_000m))]),
            ahora).Valor;
        venta.AsignarNumero(numero);
        return [venta, .. movimientos];
    }

    private Task<DateTime?> LeerAsync() =>
        new ConsultaDelUltimoRegistro(_baseDeDatos.ComoFabrica()).LeerAsync(Cancelacion);

    private async Task GuardarEnLaLibretaAsync(object[] entidades)
    {
        await using var contexto = _baseDeDatos.NuevoContexto();
        contexto.Attach(_libreta);
        contexto.AddRange(entidades);
        await contexto.SaveChangesAsync(Cancelacion);
    }

    private async Task GuardarAsync(params object[] entidades)
    {
        await using var contexto = _baseDeDatos.NuevoContexto();
        contexto.AddRange(entidades);
        await contexto.SaveChangesAsync(Cancelacion);
    }
}
