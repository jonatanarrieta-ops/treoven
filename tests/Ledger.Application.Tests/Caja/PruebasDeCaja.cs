using Ledger.Application.Caja;
using Ledger.Application.Tests.Dobles;
using Ledger.Domain.Caja;
using Ledger.Domain.Common;

namespace Ledger.Application.Tests.Caja;

// Un negocio con su caja, su reloj y lo que movió el cajón, para probar el servicio sin base de datos.
public abstract class PruebasDeCaja
{
    protected static readonly DateOnly Hoy = new(2026, 12, 22);
    protected static readonly DateOnly Ayer = new(2026, 12, 21);

    private protected PruebasDeCaja() => Servicio = new ServicioDeCaja(Cajas, Consulta, Reloj);

    protected static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    private protected CajasEnMemoria Cajas { get; } = new();

    private protected HechosEnMemoria Consulta { get; } = new();

    protected RelojAjustable Reloj { get; } = new() { Ahora = Hoy.ToDateTime(new TimeOnly(9, 0)) };

    protected ServicioDeCaja Servicio { get; }

    protected Task<EstadoDeCaja> EstadoAsync() => Servicio.ObtenerAsync(Cancelacion);

    protected async Task AbrirAsync(decimal baseInicial) =>
        (await Servicio.AbrirAsync(baseInicial, Cancelacion)).EsExitoso.ShouldBeTrue();

    protected async Task MoverAsync(TipoDeMovimientoDeCaja tipo, decimal valor) =>
        (await Servicio.MoverAsync(tipo, valor, "Motivo", Cancelacion)).EsExitoso.ShouldBeTrue();

    // La última caja, contando justo lo que debe haber.
    protected async Task CerrarAsync(decimal esperado) =>
        (await Servicio.CerrarAsync(Cajas.Cajas[^1].Id, esperado, esperado, null, Cancelacion)).EsExitoso.ShouldBeTrue();

    protected async Task AbrirElAsync(DateOnly dia, decimal baseInicial = 100_000m, bool cerrada = false)
    {
        var ahora = Reloj.Ahora;
        Reloj.Ahora = dia.ToDateTime(new TimeOnly(8, 0));
        await AbrirAsync(baseInicial);
        if (cerrada)
        {
            var estado = await EstadoAsync();
            await CerrarAsync(estado.DeHoy!.Cuenta.Esperado.Valor);
        }

        Reloj.Ahora = ahora;
    }

    protected void Cobrar(DateOnly dia, params decimal[] valores)
    {
        foreach (decimal valor in valores)
        {
            Consulta.Agregar(dia.ToDateTime(new TimeOnly(10, 0)), RubroDeCaja.Ventas, valor);
        }
    }

    protected sealed class RelojAjustable : TimeProvider
    {
        private static readonly TimeZoneInfo Colombia =
            TimeZoneInfo.CreateCustomTimeZone("Colombia", TimeSpan.FromHours(-5), "Colombia", "Colombia");

        // La hora local: en UTC ya es el día siguiente desde las 7 de la noche.
        public DateTime Ahora { get; set; }

        public override TimeZoneInfo LocalTimeZone => Colombia;

        public override DateTimeOffset GetUtcNow() => new DateTimeOffset(Ahora, Colombia.BaseUtcOffset).ToUniversalTime();
    }
}
