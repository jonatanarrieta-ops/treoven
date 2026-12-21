using System.Globalization;
using Ledger.Application.Seguridad;
using Ledger.Domain.Common;

namespace Ledger.Application.Respaldos;

public interface IServicioDeRespaldos
{
    string CarpetaPropia { get; }

    // RF-RES-01: uno por día, al abrir el programa. Devuelve false si ya existía el de hoy, y un fallo si el respaldo
    // nuevo no pasó la revisión: en ese caso no se borra ninguno de los anteriores.
    Task<Resultado<bool>> CrearAutomaticoSiFaltaAsync(CancellationToken cancellationToken = default);

    Task<Resultado<string>> CrearManualAsync(string? carpeta, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RespaldoResumen>> ListarAsync(CancellationToken cancellationToken = default);

    Task<Resultado> RestaurarAsync(string? archivo, string? contrasena, CancellationToken cancellationToken = default);
}

public sealed class ServicioDeRespaldos(IAlmacenDeRespaldos almacen, IServicioDeAcceso acceso, TimeProvider reloj)
    : IServicioDeRespaldos
{
    private const string Extension = ".zip";
    private const string FormatoDia = "yyyy-MM-dd";
    private const string FormatoMomento = "yyyy-MM-dd_HHmm";

    private const string RespaldoConDanos =
        "El respaldo se guardó, pero la revisión encontró daños en la base de datos. Conserve los respaldos anteriores " +
        "y pida ayuda técnica antes de seguir registrando datos.";

    private static readonly (string Prefijo, TipoDeRespaldo Tipo)[] Prefijos =
    [
        ("respaldo-automatico-", TipoDeRespaldo.Automatico),
        ("respaldo-antes-de-restaurar-", TipoDeRespaldo.AntesDeRestaurar),
        ("respaldo-antes-de-actualizar-", TipoDeRespaldo.AntesDeActualizar),
        ("Ledger-respaldo-", TipoDeRespaldo.Manual),
    ];

    public string CarpetaPropia => almacen.CarpetaPropia;

    public static string NombreAntesDeActualizar(DateTime ahora) =>
        Prefijo(TipoDeRespaldo.AntesDeActualizar) + ahora.ToString(FormatoMomento, CultureInfo.InvariantCulture) + Extension;

    public async Task<Resultado<bool>> CrearAutomaticoSiFaltaAsync(CancellationToken cancellationToken = default)
    {
        string nombre = Prefijo(TipoDeRespaldo.Automatico)
            + Ahora().ToString(FormatoDia, CultureInfo.InvariantCulture) + Extension;
        string ruta = Path.Combine(almacen.CarpetaPropia, nombre);
        var existentes = await ListarAsync(cancellationToken);
        if (existentes.Any(r => r.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase)))
        {
            return Resultado.Exito(false);
        }

        await almacen.CrearAsync(ruta, cancellationToken);
        var revision = await almacen.ValidarAsync(ruta, cancellationToken);
        if (!revision.EsExitoso)
        {
            return Resultado.Fallo<bool>(revision.Error!);
        }

        foreach (var sobrante in ConservacionDeRespaldos.Sobrantes(await ListarAsync(cancellationToken)))
        {
            almacen.Eliminar(sobrante.Ruta);
        }

        return Resultado.Exito(true);
    }

    public async Task<Resultado<string>> CrearManualAsync(string? carpeta, CancellationToken cancellationToken = default)
    {
        if (carpeta == almacen.CarpetaPropia)
        {
            Directory.CreateDirectory(carpeta);
        }

        if (string.IsNullOrWhiteSpace(carpeta) || !Directory.Exists(carpeta))
        {
            return Resultado.Fallo<string>("Elija una carpeta o memoria USB que exista.");
        }

        string ruta = Path.Combine(
            carpeta, Prefijo(TipoDeRespaldo.Manual) + Ahora().ToString(FormatoMomento, CultureInfo.InvariantCulture) + Extension);
        try
        {
            await almacen.CrearAsync(ruta, cancellationToken);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Resultado.Fallo<string>(
                "No se pudo guardar el respaldo en esa carpeta. Revise que la memoria siga conectada y tenga espacio.");
        }

        return (await almacen.ValidarAsync(ruta, cancellationToken)).EsExitoso
            ? Resultado.Exito(ruta)
            : Resultado.Fallo<string>(RespaldoConDanos);
    }

    public async Task<IReadOnlyList<RespaldoResumen>> ListarAsync(CancellationToken cancellationToken = default) =>
        [.. (await almacen.ListarAsync(almacen.CarpetaPropia, cancellationToken))
            .Select(a => new RespaldoResumen(a.Ruta, Path.GetFileName(a.Ruta), a.Fecha, TipoSegunNombre(Path.GetFileName(a.Ruta)), a.Bytes))
            .OrderByDescending(r => r.Fecha)];

    public async Task<Resultado> RestaurarAsync(
        string? archivo, string? contrasena, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(archivo) || !File.Exists(archivo))
        {
            return Resultado.Fallo("Ese respaldo ya no existe.");
        }

        var sesion = await acceso.IniciarSesionAsync(contrasena, cancellationToken);
        if (!sesion.EsExitoso)
        {
            return sesion;
        }

        var validacion = await almacen.ValidarAsync(archivo, cancellationToken);
        if (!validacion.EsExitoso)
        {
            return validacion;
        }

        // Si el respaldo elegido no era lo que se quería, lo de antes se puede recuperar.
        string copia = Path.Combine(
            almacen.CarpetaPropia,
            Prefijo(TipoDeRespaldo.AntesDeRestaurar) + Ahora().ToString(FormatoMomento, CultureInfo.InvariantCulture) + Extension);
        await almacen.CrearAsync(copia, cancellationToken);
        await almacen.RestaurarAsync(archivo, cancellationToken);
        return Resultado.Exito();
    }

    public static TipoDeRespaldo TipoSegunNombre(string nombre) =>
        Prefijos.FirstOrDefault(p => nombre.StartsWith(p.Prefijo, StringComparison.OrdinalIgnoreCase)) is { Prefijo: not null } encontrado
            ? encontrado.Tipo
            : TipoDeRespaldo.Manual;

    private static string Prefijo(TipoDeRespaldo tipo) => Prefijos.First(p => p.Tipo == tipo).Prefijo;

    private DateTime Ahora() => reloj.GetLocalNow().DateTime;
}
