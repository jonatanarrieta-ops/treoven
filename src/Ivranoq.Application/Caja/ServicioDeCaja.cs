using System.Globalization;
using Ivranoq.Domain.Caja;
using Ivranoq.Domain.Common;

namespace Ivranoq.Application.Caja;

public interface IServicioDeCaja
{
    Task<EstadoDeCaja> ObtenerAsync(CancellationToken cancellationToken = default);

    Task<bool> EsPrimeraVentaSinCajaAsync(CancellationToken cancellationToken = default);

    Task<HistorialDeCaja> ListarAsync(DateOnly? desde, DateOnly? hasta, CancellationToken cancellationToken = default);

    Task<Resultado> AbrirAsync(decimal baseInicial, CancellationToken cancellationToken = default);

    Task<Resultado> MoverAsync(
        TipoDeMovimientoDeCaja tipo, decimal valor, string? motivo, CancellationToken cancellationToken = default);

    Task<Resultado> CerrarAsync(
        Guid id, decimal esperadoMostrado, decimal contado, string? nota, CancellationToken cancellationToken = default);

    Task<Resultado> ReabrirAsync(CancellationToken cancellationToken = default);
}

public sealed class ServicioDeCaja(ICajaRepository repositorio, IConsultaDeCaja consulta, TimeProvider reloj) : IServicioDeCaja
{
    // La ventana de cerrar reconoce este error para volver a leer la cuenta sin perder lo contado.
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
            (await repositorio.UltimaHastaAsync(hoy, cancellationToken))?.Base.Valor)
        {
            EfectivoDespuesDeSinCerrar = sinCerrar is null ? 0m
                : hechos.Concat(await consulta.LeerHechosAsync(sinCerrar.Dia.AddDays(1), hoy.AddDays(-1), cancellationToken))
                    .Sum(h => h.Valor.Valor),
        };
    }

    public async Task<bool> EsPrimeraVentaSinCajaAsync(CancellationToken cancellationToken = default)
    {
        var hoy = DateOnly.FromDateTime(Ahora());
        return await repositorio.DelDiaAsync(hoy, cancellationToken) is null
            && await repositorio.SinCerrarAntesDeAsync(hoy, cancellationToken) is null
            && !await consulta.HuboVentasAsync(hoy, cancellationToken);
    }

    public async Task<HistorialDeCaja> ListarAsync(
        DateOnly? desde, DateOnly? hasta, CancellationToken cancellationToken = default)
    {
        // Los días anteriores a la primera caja no cuentan como "sin caja", porque el negocio todavía no la usaba.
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

        var cuenta = await CalcularAsync(caja, cancellationToken);
        // Si ya está cerrada, el error lo da Cerrar.
        if (!caja.EstaCerrada && Money.De(esperadoMostrado).EnPesos() != cuenta.Esperado.EnPesos())
        {
            return Resultado.Fallo(CambioLoEsperado);
        }

        return await GuardarSiSePudoAsync(
            caja, caja.Cerrar(cuenta, Money.De(contado), nota, Ahora()), cancellationToken);
    }

    public async Task<Resultado> ReabrirAsync(CancellationToken cancellationToken = default)
    {
        // Se busca la última y no la de hoy. Si ya pasó la medianoche, el dominio explica por qué no se puede.
        var hoy = DateOnly.FromDateTime(Ahora());
        var caja = await repositorio.UltimaHastaAsync(hoy, cancellationToken);
        return caja is null
            ? Resultado.Fallo("Todavía no se ha abierto ninguna caja.")
            : await GuardarSiSePudoAsync(caja, caja.Reabrir(hoy), cancellationToken);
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
        // Un cambio de rubro puede dejar el mismo total, así que se compara la cuenta entera.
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
