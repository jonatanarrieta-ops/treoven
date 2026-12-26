using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Treoven.Domain.Caja;
using Treoven.Domain.Common;
using Treoven.Infrastructure.Persistencia.Repositorios;

namespace Treoven.Infrastructure.Tests.Persistencia;

public sealed class CajaRepositoryTests : IAsyncLifetime
{
    private static readonly DateTime Ahora = new(2026, 12, 22, 8, 15, 0);
    private static readonly DateOnly Hoy = DateOnly.FromDateTime(Ahora);
    private static readonly Money Base = Money.De(100_000m);

    // Un valor distinto en cada rubro: dos columnas cruzadas se notarían.
    private static readonly CuentaDeCaja Cuenta = new(
        Base, Money.De(453_000.50m), Money.De(50_000m), Money.De(-18_000m), Money.De(30_000m), Money.De(-150_000m), Money.De(-35_000m));

    private BaseDeDatosEnMemoria _baseDeDatos = null!;
    private CajaRepository _cajas = null!;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        _cajas = new CajaRepository(_baseDeDatos.ComoFabrica());
    }

    public ValueTask DisposeAsync() => _baseDeDatos.DisposeAsync();

    [Fact]
    public async Task Abierta_SeGuardaYSeLeeSinCierre()
    {
        Guid id = await GuardarAsync(Ahora);

        var caja = await LeerAsync(id);
        caja.Dia.ShouldBe(Hoy);
        caja.Base.ShouldBe(Base);
        caja.Abierta.ShouldBe(Ahora);
        caja.Movimientos.ShouldBeEmpty();
        ComprobarQueEstaAbierta(caja);
    }

    [Fact]
    public async Task Movimientos_SeInsertanUnoAUno()
    {
        Guid id = await GuardarAsync(Ahora);

        await MoverAsync(id, TipoDeMovimientoDeCaja.Entrada, 30_000m, "Sencillo", Ahora.AddHours(1));
        await MoverAsync(id, TipoDeMovimientoDeCaja.Retiro, 20_000m, "Banco", Ahora.AddHours(2));

        (await LeerAsync(id)).Movimientos.Select(m => (m.Tipo, m.Valor.Valor, m.Motivo, m.Momento)).ShouldBe(
        [
            (TipoDeMovimientoDeCaja.Entrada, 30_000m, "Sencillo", Ahora.AddHours(1)),
            (TipoDeMovimientoDeCaja.Retiro, 20_000m, "Banco", Ahora.AddHours(2)),
        ]);
    }

    [Fact]
    public async Task Cerrar_GuardaLoContadoLaNotaYLaCuentaEntera()
    {
        Guid id = await GuardarAsync(Ahora);
        await MoverAsync(id, TipoDeMovimientoDeCaja.Entrada, 30_000m, "Sencillo", Ahora.AddHours(1));

        await CerrarAsync(id, Cuenta, 425_000m, "Un vuelto mal dado");

        var caja = await LeerAsync(id);
        caja.Cierre.ShouldBe(Cuenta);
        caja.Contado.ShouldBe(Money.De(425_000m));
        caja.Nota.ShouldBe("Un vuelto mal dado");
        caja.Cerrada.ShouldBe(Ahora.AddHours(10));
        caja.Movimientos.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Reabrir_BorraElCierreGuardadoYDejaCerrarOtraVez()
    {
        Guid id = await GuardarAsync(Ahora);
        await CerrarAsync(id, Cuenta, 425_000m, "Un vuelto mal dado");

        var caja = await LeerAsync(id);
        caja.Reabrir(Hoy).EsExitoso.ShouldBeTrue();
        await _cajas.ActualizarAsync(caja, Cancelacion);

        ComprobarQueEstaAbierta(await LeerAsync(id));

        var otraCuenta = Cuenta with { Ventas = Money.De(500_000m) };
        await CerrarAsync(id, otraCuenta, 477_000m, null);

        (await LeerAsync(id)).Cierre.ShouldBe(otraCuenta);
    }

    // Último recurso contra el doble clic: el servicio ya lo revisa antes.
    [Fact]
    public async Task DosCajasElMismoDia_LoRechazaLaBaseDeDatos()
    {
        await GuardarAsync(Ahora);

        var excepcion = await Should.ThrowAsync<DbUpdateException>(() => GuardarAsync(Ahora.AddHours(1)));

        excepcion.InnerException!.Message.ShouldContain("UNIQUE");
        (await _cajas.ListarAsync(null, null, Cancelacion)).ShouldHaveSingleItem();
    }

    [Theory]
    [InlineData("UPDATE MovimientoDeCaja SET ValorCentavos = 0", "CK_MovimientoDeCaja_Valor")]
    [InlineData("UPDATE MovimientoDeCaja SET Tipo = 3", "CK_MovimientoDeCaja_Tipo")]
    [InlineData("UPDATE CajaDiaria SET BaseCentavos = -1", "CK_CajaDiaria_Base")]
    public async Task ValoresImposibles_LosRechazaLaBaseDeDatos(string sql, string restriccion)
    {
        Guid id = await GuardarAsync(Ahora);
        await MoverAsync(id, TipoDeMovimientoDeCaja.Entrada, 30_000m, "Sencillo", Ahora);
        await using var contexto = _baseDeDatos.NuevoContexto();

        var excepcion = await Should.ThrowAsync<SqliteException>(() => contexto.Database.ExecuteSqlRawAsync(sql, Cancelacion));

        excepcion.Message.ShouldContain(restriccion);
    }

    [Fact]
    public async Task Busquedas_PorDiaYPorEstado()
    {
        (await _cajas.PrimerDiaAsync(Cancelacion)).ShouldBeNull();
        (await _cajas.UltimaHastaAsync(Hoy, Cancelacion)).ShouldBeNull();

        Guid hace3 = await GuardarAsync(Ahora.AddDays(-3));
        Guid hace2 = await GuardarAsync(Ahora.AddDays(-2));
        Guid ayer = await GuardarAsync(Ahora.AddDays(-1));
        Guid hoy = await GuardarAsync(Ahora);
        await CerrarAsync(hace3, Cuenta, Cuenta.Esperado.Valor, "Nota");

        (await _cajas.PrimerDiaAsync(Cancelacion)).ShouldBe(Hoy.AddDays(-3));
        (await _cajas.UltimaHastaAsync(Hoy, Cancelacion))!.Id.ShouldBe(hoy);
        (await _cajas.UltimaHastaAsync(Hoy.AddDays(-1), Cancelacion))!.Id.ShouldBe(ayer);
        (await _cajas.UltimaHastaAsync(Hoy.AddDays(-4), Cancelacion)).ShouldBeNull();
        (await _cajas.DelDiaAsync(Hoy.AddDays(-1), Cancelacion))!.Id.ShouldBe(ayer);
        (await _cajas.DelDiaAsync(Hoy.AddDays(1), Cancelacion)).ShouldBeNull();
        (await _cajas.SinCerrarAntesDeAsync(Hoy, Cancelacion))!.Id.ShouldBe(hace2);
        (await _cajas.SinCerrarAntesDeAsync(Hoy.AddDays(-2), Cancelacion)).ShouldBeNull();
        (await ListarAsync(null, null)).ShouldBe([hoy, ayer, hace2, hace3]);
        (await ListarAsync(Hoy.AddDays(-2), Hoy.AddDays(-1))).ShouldBe([ayer, hace2]);
    }

    private async Task<IEnumerable<Guid>> ListarAsync(DateOnly? desde, DateOnly? hasta) =>
        (await _cajas.ListarAsync(desde, hasta, Cancelacion)).Select(c => c.Id);

    private async Task<Guid> GuardarAsync(DateTime abierta)
    {
        var caja = CajaDiaria.Abrir(Base, abierta).Valor;
        await _cajas.AgregarAsync(caja, Cancelacion);
        return caja.Id;
    }

    private async Task<CajaDiaria> LeerAsync(Guid id) => (await _cajas.ObtenerAsync(id, Cancelacion)).ShouldNotBeNull();

    private async Task MoverAsync(Guid id, TipoDeMovimientoDeCaja tipo, decimal valor, string motivo, DateTime momento)
    {
        var caja = await LeerAsync(id);
        caja.Mover(tipo, Money.De(valor), motivo, Base, momento).EsExitoso.ShouldBeTrue();
        await _cajas.ActualizarAsync(caja, Cancelacion);
    }

    private async Task CerrarAsync(Guid id, CuentaDeCaja cuenta, decimal contado, string? nota)
    {
        var caja = await LeerAsync(id);
        caja.Cerrar(cuenta, Money.De(contado), nota, Ahora.AddHours(10)).EsExitoso.ShouldBeTrue();
        await _cajas.ActualizarAsync(caja, Cancelacion);
    }

    private static void ComprobarQueEstaAbierta(CajaDiaria caja)
    {
        caja.Cerrada.ShouldBeNull();
        caja.Contado.ShouldBeNull();
        caja.Nota.ShouldBeNull();
        caja.Cierre.ShouldBeNull();
    }
}
