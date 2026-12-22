using System.Globalization;
using Ledger.Domain.Caja;
using Ledger.Domain.Common;

namespace Ledger.Application.Caja;

public interface IServicioDeCaja
{
    Task<EstadoDeCaja> ObtenerAsync(CancellationToken cancellationToken = default);

    // Verdadero si hoy no hay ventas ni caja, ni quedó otra sin cerrar. Se lee en cada venta: no trae la cuenta.
    Task<bool> EsPrimeraVentaSinCajaAsync(CancellationToken cancellationToken = default);

    Task<HistorialDeCaja> ListarAsync(DateOnly? desde, DateOnly? hasta, CancellationToken cancellationToken = default);

    Task<Resultado> AbrirAsync(decimal baseInicial, CancellationToken cancellationToken = default);

    Task<Resultado> MoverAsync(
        TipoDeMovimientoDeCaja tipo, decimal valor, string? motivo, CancellationToken cancellationToken = default);

    // Falla con CambioLoEsperado si lo que debe haber ya no es lo que se mostró: no se cierra con una cifra que nadie vio.
    Task<Resultado> CerrarAsync(
        Guid id, decimal esperadoMostrado, decimal contado, string? nota, CancellationToken cancellationToken = default);

    Task<Resultado> ReabrirAsync(CancellationToken cancellationToken = default);
}

public sealed class ServicioDeCaja(ICajaRepository repositorio, IConsultaDeCaja consulta, TimeProvider reloj) : IServicioDeCaja
{
    // La ventana de cerrar lo distingue de los demás errores: vuelve a leer la cuenta y conserva lo contado.
    public const string CambioLoEsperado = "Entró o salió plata mientras contaba. Revise la cuenta y ciérrela otra vez.";

    private static readonly CultureInfo Colombia = CultureInfo.GetCultureInfo("es-CO");

    public async Task<EstadoDeCaja> ObtenerAsync(CancellationToken cancellationToken = default)
    {
        var hoy = DateOnly.FromDateTime(Ahora());
        var deHoy = await repositorio.DelDiaAsync(hoy, cancellationToken);
        var sinCerrar = await repositorio.SinCerrarAntesDeAsync(hoy, cancellationToken);
        var hechos = await LeerHechosAsync(hoy, deHoy, cancellationToken);

        return new EstadoDeCaja(
            hoy,
            deHoy is null ? null : Resumir(deHoy, hechos),
            sinCerrar is null ? null : Resumir(sinCerrar, await LeerHechosAsync(sinCerrar.Dia, sinCerrar, cancellationToken)),
            hechos,
            await consulta.LeerOtrosPagosAsync(hoy, cancellationToken),
            (await repositorio.UltimaAsync(cancellationToken))?.Base.Valor)
        {
            EfectivoDespues = sinCerrar is null ? 0m
                : hechos.Concat(await consulta.LeerHechosAsync(sinCerrar.Dia.AddDays(1), hoy.AddDays(-1), cancellationToken))
                    .Sum(h => h.Valor.Valor),
        };
    }

    public async Task<bool> EsPrimeraVentaSinCajaAsync(CancellationToken cancellationToken = default)
    {
        var hoy = DateOnly.FromDateTime(Ahora());
        return await repositorio.DelDiaAsync(hoy, cancellationToken) is null
            && await repositorio.SinCerrarAntesDeAsync(hoy, cancellationToken) is null
            && !await consulta.HayVentasAsync(hoy, cancellationToken);
    }

    public async Task<HistorialDeCaja> ListarAsync(
        DateOnly? desde, DateOnly? hasta, CancellationToken cancellationToken = default)
    {
        // Antes de la primera caja el negocio no la usaba: esos días no cuentan como "sin caja".
        if (await repositorio.PrimerDiaAsync(cancellationToken) is not DateOnly primerDia)
        {
            return new HistorialDeCaja([], []);
        }

        var hoy = DateOnly.FromDateTime(Ahora());
        var cajas = await repositorio.ListarAsync(desde, hasta, cancellationToken);
        var hechos = (await consulta.LeerHechosAsync(desde > primerDia ? desde : primerDia, hasta, cancellationToken))
            .ToLookup(h => DateOnly.FromDateTime(h.Momento));
        var conCaja = cajas.Select(c => c.Dia).ToHashSet();

        return new HistorialDeCaja(
            [.. cajas.Select(c => Resumir(c, Reunir(hechos[c.Dia], c)))],
            [
                .. hechos
                    .Where(dia => dia.Key < hoy && !conCaja.Contains(dia.Key))
                    .Select(dia => ResumirSinCaja(dia.Key, dia))
                    .Where(dia => dia.Cobros > 0)
                    .OrderByDescending(dia => dia.Dia),
            ]);
    }

    public async Task<Resultado> AbrirAsync(decimal baseInicial, CancellationToken cancellationToken = default)
    {
        var ahora = Ahora();
        var hoy = DateOnly.FromDateTime(ahora);
        if (await repositorio.DelDiaAsync(hoy, cancellationToken) is { } deHoy)
        {
            return Resultado.Fallo(deHoy.EstaCerrada ? "La caja de hoy ya está cerrada." : "La caja de hoy ya está abierta.");
        }

        if (await repositorio.SinCerrarAntesDeAsync(hoy, cancellationToken) is { } sinCerrar)
        {
            return Resultado.Fallo($"Primero cierre la caja del {sinCerrar.Dia.ToString("dddd d 'de' MMMM", Colombia)}.");
        }

        var caja = CajaDiaria.Abrir(Money.De(baseInicial), ahora);
        if (!caja.EsExitoso)
        {
            return Resultado.Fallo(caja.Error!);
        }

        await repositorio.AgregarAsync(caja.Valor, cancellationToken);
        return Resultado.Exito();
    }

    public async Task<Resultado> MoverAsync(
        TipoDeMovimientoDeCaja tipo, decimal valor, string? motivo, CancellationToken cancellationToken = default)
    {
        var ahora = Ahora();
        var caja = await repositorio.DelDiaAsync(DateOnly.FromDateTime(ahora), cancellationToken);
        if (caja is null)
        {
            return Resultado.Fallo("Abra la caja de hoy para registrar esto.");
        }

        var cuenta = await CalcularAsync(caja, cancellationToken);
        return await GuardarSiSePudoAsync(
            caja, caja.Mover(tipo, Money.De(valor), motivo, cuenta.Esperado, ahora), cancellationToken);
    }

    public async Task<Resultado> CerrarAsync(
        Guid id, decimal esperadoMostrado, decimal contado, string? nota, CancellationToken cancellationToken = default)
    {
        var caja = await repositorio.ObtenerAsync(id, cancellationToken);
        if (caja is null)
        {
            return Resultado.Fallo("La caja no existe.");
        }

        // En pesos enteros, como se ve en pantalla. Si ya está cerrada, eso es lo que hay que decir.
        var cuenta = await CalcularAsync(caja, cancellationToken);
        if (!caja.EstaCerrada && Money.De(esperadoMostrado).EnPesos() != cuenta.Esperado.EnPesos())
        {
            return Resultado.Fallo(CambioLoEsperado);
        }

        return await GuardarSiSePudoAsync(
            caja, caja.Cerrar(cuenta, Money.De(contado), nota, Ahora()), cancellationToken);
    }

    public async Task<Resultado> ReabrirAsync(CancellationToken cancellationToken = default)
    {
        // La última, y no la de hoy: si ya pasó la medianoche, el dominio explica por qué no se puede.
        var caja = await repositorio.UltimaAsync(cancellationToken);
        return caja is null
            ? Resultado.Fallo("Todavía no se ha abierto ninguna caja.")
            : await GuardarSiSePudoAsync(caja, caja.Reabrir(DateOnly.FromDateTime(Ahora())), cancellationToken);
    }

    private DateTime Ahora() => reloj.GetLocalNow().DateTime;

    private async Task<Resultado> GuardarSiSePudoAsync(
        CajaDiaria caja, Resultado resultado, CancellationToken cancellationToken)
    {
        if (resultado.EsExitoso)
        {
            await repositorio.ActualizarAsync(caja, cancellationToken);
        }

        return resultado;
    }

    private async Task<CuentaDeCaja> CalcularAsync(CajaDiaria caja, CancellationToken cancellationToken) =>
        CuentaDeCaja.De(caja.Base, await LeerHechosAsync(caja.Dia, caja, cancellationToken));

    private async Task<IReadOnlyList<HechoDeCaja>> LeerHechosAsync(
        DateOnly dia, CajaDiaria? caja, CancellationToken cancellationToken) =>
        Reunir(await consulta.LeerHechosAsync(dia, dia, cancellationToken), caja);

    // Todo lo que movió el cajón en un día, del más reciente al más antiguo. De esta lista salen la cuenta y lo que se ve.
    private static IReadOnlyList<HechoDeCaja> Reunir(IEnumerable<HechoDeCaja> delDia, CajaDiaria? caja) =>
    [
        .. delDia
            .Concat(caja?.Movimientos.Select(m => m.ComoHecho()) ?? [])
            .OrderBy(h => h.Momento)
            .ThenBy(h => h.EsAnulacion)
            .Reverse(),
    ];

    private static DiaDeCaja Resumir(CajaDiaria caja, IReadOnlyList<HechoDeCaja> hechos)
    {
        // Se compara la cuenta entera: un cambio de rubro puede dejar el mismo total.
        var actual = CuentaDeCaja.De(caja.Base, hechos);
        return new DiaDeCaja(
            caja.Id,
            caja.Dia,
            caja.Abierta,
            caja.Cerrada,
            caja.Contado?.Valor,
            caja.Nota,
            caja.Cierre ?? actual,
            caja.Cierre is { } cierre && cierre != actual ? actual : null);
    }

    private static DiaSinCaja ResumirSinCaja(DateOnly dia, IEnumerable<HechoDeCaja> hechos)
    {
        var cobros = hechos.Where(h => h.Rubro is RubroDeCaja.Ventas or RubroDeCaja.Abonos).ToList();
        return new DiaSinCaja(dia, cobros.Sum(h => h.Valor.Valor), cobros.Sum(h => h.EsAnulacion ? -1 : 1));
    }
}
