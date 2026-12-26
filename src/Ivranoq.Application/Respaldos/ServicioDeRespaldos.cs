using System.Globalization;
using Ivranoq.Application.Common;
using Ivranoq.Application.Seguridad;
using Ivranoq.Domain.Common;

namespace Ivranoq.Application.Respaldos;

public interface IServicioDeRespaldos
{
    string CarpetaPropia { get; }

    // Devuelve falso si ya existía el de hoy. Si el nuevo no pasa la revisión, se descarta y los anteriores se quedan.
    Task<Resultado<bool>> CrearAutomaticoSiFaltaAsync(CancellationToken cancellationToken = default);

    Task<Resultado<string>> CrearManualAsync(string? carpeta, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RespaldoResumen>> ListarAsync(CancellationToken cancellationToken = default);

    Task<FinDeLaRestauracion> RestaurarAsync(string? archivo, string? contrasena, CancellationToken cancellationToken = default);
}

public sealed class ServicioDeRespaldos(
    IAlmacenDeRespaldos almacen,
    IServicioDeAcceso acceso,
    IConsultaDelUltimoRegistro ultimoRegistro,
    TimeProvider reloj) : IServicioDeRespaldos
{
    private const string Extension = ".zip";
    private const string FormatoDia = "yyyy-MM-dd";
    private const string FormatoMomento = "yyyy-MM-dd_HHmm";

    private const string QueHacerConDanos =
        " Conserve los respaldos anteriores y pida ayuda técnica antes de seguir registrando datos.";

    private const string RespaldoConDanos =
        "El respaldo se guardó, pero la revisión encontró daños en la base de datos." + QueHacerConDanos;

    private const string BaseDanada = "No se pudo hacer el respaldo porque la base de datos está dañada." + QueHacerConDanos;

    private const string RespaldoSinRevisar =
        "El respaldo se guardó, pero no se pudo revisar. Revise que la memoria siga conectada y que el computador tenga " +
        "espacio, y haga otro.";

    private const string DatosIguales = " Sus datos siguen como estaban.";

    private const string NoSePudoLeer = "No se pudo leer el respaldo. Revise la memoria y el espacio del computador.";

    private const string NoSePudoRestaurar =
        "No se pudo restaurar." + DatosIguales + " Revise que el computador tenga espacio y que ningún otro programa esté " +
        "usando las fotos.";

    private const string NoSePudoCopiarLoActual =
        "No se pudo restaurar porque no se pudo guardar antes una copia de lo actual." + DatosIguales + " Pida ayuda técnica.";

    private const string FaltaDevolverLasFotos =
        "No se pudo restaurar el respaldo. Las ventas y los demás datos siguen como estaban, pero otro programa no dejó " +
        "devolver las fotos a su sitio.\n\nIvranoq se va a reiniciar para devolverlas.";

    private static readonly (string Prefijo, TipoDeRespaldo Tipo)[] Prefijos =
    [
        ("respaldo-automatico-", TipoDeRespaldo.Automatico),
        ("respaldo-antes-de-restaurar-", TipoDeRespaldo.AntesDeRestaurar),
        ("respaldo-antes-de-actualizar-", TipoDeRespaldo.AntesDeActualizar),
        ("Ivranoq-respaldo-", TipoDeRespaldo.Manual),
    ];

    public string CarpetaPropia => almacen.CarpetaPropia;

    public static string NombreAntesDeActualizar(DateTime ahora) => NombreConMomento(TipoDeRespaldo.AntesDeActualizar, ahora);

    public static bool EsNombrePropio(string nombre) =>
        Prefijos.Any(p => nombre.StartsWith(p.Prefijo, StringComparison.OrdinalIgnoreCase));

    public async Task<Resultado<bool>> CrearAutomaticoSiFaltaAsync(CancellationToken cancellationToken = default)
    {
        string nombre = Prefijo(TipoDeRespaldo.Automatico)
            + Ahora().ToString(FormatoDia, CultureInfo.InvariantCulture) + Extension;
        string ruta = Path.Combine(almacen.CarpetaPropia, nombre);
        var existentes = await ListarAsync(cancellationToken);

        // Si se anotó algo después de "ahora", el reloj se atrasó y el que existe puede ser de otro día real.
        if (existentes.Any(r => r.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase))
            && !(await ultimoRegistro.LeerAsync(cancellationToken) > Ahora()))
        {
            return Resultado.Exito(false);
        }

        string creado = await CrearConOtroIntentoAsync(ruta, cancellationToken);
        Resultado revision;
        try
        {
            revision = await almacen.ValidarAsync(creado, cancellationToken);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Si se quedara, contaría como el de hoy y nadie lo revisaría.
            almacen.Eliminar(creado);
            throw;
        }

        if (!revision.EsExitoso)
        {
            // Si se quedara, podría terminar siendo el único guardado de su mes.
            almacen.Eliminar(creado);
            return Resultado.Fallo<bool>(revision.Error!);
        }

        // Con el reloj del equipo atrasado, el recién creado parece el más viejo.
        foreach (var sobrante in ConservacionDeRespaldos.Sobrantes(await ListarAsync(cancellationToken))
                     .Where(r => !r.Ruta.Equals(creado, StringComparison.OrdinalIgnoreCase)))
        {
            almacen.Eliminar(sobrante.Ruta);
        }

        return Resultado.Exito(true);
    }

    // Mientras tanto se puede cambiar o borrar una foto, y la copia falla si justo iba por ella.
    private async Task<string> CrearConOtroIntentoAsync(string ruta, CancellationToken cancellationToken)
    {
        try
        {
            return await almacen.CrearAsync(ruta, cancellationToken);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return await almacen.CrearAsync(ruta, cancellationToken);
        }
    }

    public async Task<Resultado<string>> CrearManualAsync(string? carpeta, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(carpeta) || (carpeta != almacen.CarpetaPropia && !Directory.Exists(carpeta)))
        {
            return Resultado.Fallo<string>("Elija una carpeta o memoria USB que exista.");
        }

        string ruta;
        try
        {
            ruta = await almacen.CrearAsync(
                Path.Combine(carpeta, NombreConMomento(TipoDeRespaldo.Manual, Ahora())), cancellationToken);
        }
        catch (InvalidDataException)
        {
            return Resultado.Fallo<string>(BaseDanada);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Resultado.Fallo<string>(
                "No se pudo guardar el respaldo en esa carpeta. Revise que la memoria siga conectada y tenga espacio.");
        }

        try
        {
            return (await almacen.ValidarAsync(ruta, cancellationToken)).EsExitoso
                ? Resultado.Exito(ruta)
                : Resultado.Fallo<string>(RespaldoConDanos);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Resultado.Fallo<string>(RespaldoSinRevisar);
        }
    }

    public async Task<IReadOnlyList<RespaldoResumen>> ListarAsync(CancellationToken cancellationToken = default) =>
        [.. (await almacen.ListarAsync(almacen.CarpetaPropia, cancellationToken))
            .Select(a => new RespaldoResumen(a.Ruta, Path.GetFileName(a.Ruta), a.Fecha, TipoSegunNombre(Path.GetFileName(a.Ruta)), a.Bytes))
            .OrderByDescending(r => r.Fecha)];

    public async Task<FinDeLaRestauracion> RestaurarAsync(
        string? archivo, string? contrasena, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(archivo) || !File.Exists(archivo))
        {
            return FinDeLaRestauracion.Fallo("Ese respaldo ya no existe.");
        }

        var sesion = await acceso.IniciarSesionAsync(contrasena, cancellationToken);
        if (!sesion.EsExitoso)
        {
            return FinDeLaRestauracion.Fallo(sesion.Error!);
        }

        try
        {
            var validacion = await almacen.ValidarAsync(archivo, cancellationToken);
            if (!validacion.EsExitoso)
            {
                return FinDeLaRestauracion.Fallo(validacion.Error!);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return FinDeLaRestauracion.Fallo(NoSePudoLeer + DatosIguales);
        }

        return await ReemplazarLoActualAsync(archivo, cancellationToken);
    }

    private async Task<FinDeLaRestauracion> ReemplazarLoActualAsync(string archivo, CancellationToken cancellationToken)
    {
        bool hayCopia = false;
        try
        {
            string copia = Path.Combine(almacen.CarpetaPropia, NombreConMomento(TipoDeRespaldo.AntesDeRestaurar, Ahora()));
            await almacen.CrearAsync(copia, cancellationToken);
            hayCopia = true;
            await almacen.RestaurarAsync(archivo, cancellationToken);
            return FinDeLaRestauracion.Completa;
        }
        catch (RestauracionAMediasException)
        {
            return FinDeLaRestauracion.FalloYHayQueReiniciar(FaltaDevolverLasFotos);
        }
        catch (InvalidDataException)
        {
            return FinDeLaRestauracion.Fallo(hayCopia ? "Ese respaldo está dañado." + DatosIguales : NoSePudoCopiarLoActual);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return FinDeLaRestauracion.Fallo(NoSePudoRestaurar);
        }
    }

    public static TipoDeRespaldo TipoSegunNombre(string nombre) =>
        Prefijos.FirstOrDefault(p => nombre.StartsWith(p.Prefijo, StringComparison.OrdinalIgnoreCase)) is { Prefijo: not null } encontrado
            ? encontrado.Tipo
            : TipoDeRespaldo.Manual;

    private static string NombreConMomento(TipoDeRespaldo tipo, DateTime momento) =>
        Prefijo(tipo) + momento.ToString(FormatoMomento, CultureInfo.InvariantCulture) + Extension;

    private static string Prefijo(TipoDeRespaldo tipo) => Prefijos.First(p => p.Tipo == tipo).Prefijo;

    private DateTime Ahora() => reloj.GetLocalNow().DateTime;
}
