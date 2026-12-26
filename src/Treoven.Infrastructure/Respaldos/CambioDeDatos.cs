using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Treoven.Application.Respaldos;
using Treoven.Infrastructure.Almacenamiento;
using Treoven.Infrastructure.Persistencia;

namespace Treoven.Infrastructure.Respaldos;

// Cambia la base y las fotos sin que un corte de luz deje las de un respaldo con las de otro. Vale lo que diga la base, que
// SQLite cambia entera o nada: la nueva llega con una marca, y mientras exista la carpeta ".anteriores" esa marca dice si hay
// que terminar o devolver las fotos.
public sealed partial class CambioDeDatos(RutasDeDatos rutas, ILogger<CambioDeDatos> logger)
{
    private const int Marca = 1;
    private const int SinMarca = 0;
    private const int IntentosDeMover = 5;

    private static readonly TimeSpan EsperaEntreIntentos = TimeSpan.FromMilliseconds(200);

    private readonly string _imagenes = Path.GetDirectoryName(rutas.CarpetaImagenesProductos)!;

    public string CarpetaDeImagenesNuevas => _imagenes + ".restaurando";

    private string Anteriores => _imagenes + ".anteriores";

    private string PrefijoParaBorrar => _imagenes + ".para-borrar-";

    // Antes hay que llamar a Recuperar y dejar las fotos nuevas en CarpetaDeImagenesNuevas.
    public void Reemplazar(string baseNueva)
    {
        // Con algo pendiente, un corte aquí se confundiría con una restauración terminada.
        if (Directory.Exists(Anteriores) || BaseMarcada())
        {
            throw new IOException("La restauración anterior no se ha terminado de limpiar.");
        }

        ArchivoSqlite.EscribirNumeroDeUsuario(baseNueva, Marca);
        try
        {
            // Aunque no haya fotos, ".anteriores" tiene que existir: es lo que avisa que se quedó a medias.
            Directory.CreateDirectory(_imagenes);

            // Las fotos van primero porque, si alguna está en uso, falla aquí, antes de tocar la base.
            Mover(_imagenes, Anteriores);
            Mover(CarpetaDeImagenesNuevas, _imagenes);
            SqliteConnection.ClearAllPools();
            ArchivoSqlite.Copiar(baseNueva, rutas.ArchivoBaseDeDatos);
        }
        catch (Exception ex)
        {
            if (!QuedoRestaurada(ex))
            {
                throw;
            }

            return;
        }

        Terminar();
        BorrarSobrantes();
    }

    public bool Recuperar()
    {
        bool restaurada = BaseMarcada();
        if (restaurada)
        {
            Terminar();
        }
        else if (Directory.Exists(Anteriores))
        {
            LogDevolviendoFotos(logger);
            if (Directory.Exists(_imagenes))
            {
                Apartar(_imagenes);
            }

            Mover(Anteriores, _imagenes);
        }

        BorrarSobrantes();
        return restaurada;
    }

    public void BorrarSobrantes()
    {
        foreach (string sobrante in BuscarSobrantes())
        {
            try
            {
                Directory.Delete(sobrante, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                LogSinBorrar(logger, ex, sobrante);
            }
        }
    }

    private IEnumerable<string> BuscarSobrantes()
    {
        string carpeta = Path.GetDirectoryName(_imagenes)!;
        try
        {
            return Directory.Exists(carpeta)
                ? [.. Directory.GetDirectories(carpeta, Path.GetFileName(PrefijoParaBorrar) + "*")
                    .Append(CarpetaDeImagenesNuevas).Where(Directory.Exists)]
                : [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LogSinBorrar(logger, ex, carpeta);
            return [];
        }
    }

    private bool QuedoRestaurada(Exception causa)
    {
        try
        {
            return Recuperar();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SqliteException)
        {
            throw new RestauracionAMediasException(new AggregateException(causa, ex));
        }
    }

    // La base nueva ya vale. Lo que falle aquí se vuelve a intentar al abrir y no debe parecer una restauración fallida.
    private void Terminar()
    {
        try
        {
            BorrarRecibos();
            if (Directory.Exists(Anteriores))
            {
                Apartar(Anteriores);
            }

            // Al final: sin la marca, ".anteriores" significaría que hay que devolver las fotos.
            ArchivoSqlite.EscribirNumeroDeUsuario(rutas.ArchivoBaseDeDatos, SinMarca);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SqliteException)
        {
            LogSinTerminar(logger, ex);
        }
    }

    // Podrían no coincidir con la base restaurada, y cada uno se vuelve a crear desde su venta (ADR-0014).
    private void BorrarRecibos()
    {
        if (!Directory.Exists(rutas.CarpetaRecibos))
        {
            return;
        }

        foreach (string recibo in Directory.EnumerateFiles(rutas.CarpetaRecibos, "*.pdf", new EnumerationOptions()))
        {
            try
            {
                File.Delete(recibo);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                LogSinBorrar(logger, ex, recibo);
            }
        }
    }

    private bool BaseMarcada() =>
        File.Exists(rutas.ArchivoBaseDeDatos) && ArchivoSqlite.LeerNumeroDeUsuario(rutas.ArchivoBaseDeDatos) == Marca;

    private void Apartar(string carpeta) => Mover(carpeta, PrefijoParaBorrar + Guid.NewGuid().ToString("N"));

    // Windows no deja mover una carpeta si algo de adentro está abierto, y el antivirus abre un instante lo recién escrito.
    private static void Mover(string origen, string destino)
    {
        for (int intento = 1; ; intento++)
        {
            try
            {
                Directory.Move(origen, destino);
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException && intento < IntentosDeMover)
            {
                Thread.Sleep(EsperaEntreIntentos);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Una restauración no terminó; se devuelven las fotos de antes")]
    private static partial void LogDevolviendoFotos(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Quedó algo por limpiar después de restaurar; se intentará al abrir")]
    private static partial void LogSinTerminar(ILogger logger, Exception excepcion);

    [LoggerMessage(Level = LogLevel.Warning, Message = "No se pudo limpiar {Ruta} después de restaurar")]
    private static partial void LogSinBorrar(ILogger logger, Exception excepcion, string ruta);
}
