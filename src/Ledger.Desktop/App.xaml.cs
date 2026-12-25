using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using Ledger.Application;
using Ledger.Application.Configuracion;
using Ledger.Desktop.Arranque;
using Ledger.Desktop.Asistente;
using Ledger.Desktop.Common;
using Ledger.Desktop.Respaldos;
using Ledger.Desktop.Seguridad;
using Ledger.Desktop.Shell;
using Ledger.Desktop.Tema;
using Ledger.Domain.Configuracion;
using Ledger.Infrastructure;
using Ledger.Infrastructure.Almacenamiento;
using Ledger.Infrastructure.Persistencia;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Serilog;
using Serilog.Events;
using ILogger = Microsoft.Extensions.Logging.ILogger;

namespace Ledger.Desktop;

public partial class App : System.Windows.Application
{
    private const int DiasDeLogsConservados = 15;

    private const int CodigoSalidaErrorAlIniciar = 1;

    private static readonly TimeSpan CadaCuantoSeMiraElDia = TimeSpan.FromMinutes(1);

    private readonly RutasDeDatos _rutas;
    private ILogger _logger = NullLogger.Instance;
    private IHost? _host;
    private InstanciaUnica? _instancia;

    private IServiceProvider Servicios =>
        _host?.Services ?? throw new InvalidOperationException("El programa todavía no se ha preparado.");

    public App()
    {
        AplicarCulturaDeColombia();
        _rutas = RutasDeDatos.PorDefecto();
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            _host = CrearConstructor(_rutas).Build();
        }
        catch (Exception)
        {
            // Todavía no hay registro propio. Al relanzarla, el detalle queda en el Visor de eventos de Windows.
            MostrarError(AvisosDeArranque.NoAbrio);
            throw;
        }

        await ArranqueVigilado.EjecutarAsync(
            () => IniciarAsync(e.Args), AvisarQueNoAbrio, () => Shutdown(CodigoSalidaErrorAlIniciar));
    }

    protected override void OnExit(ExitEventArgs e)
    {
        LogCerrado(_logger, e.ApplicationExitCode);

        // Liberar el contenedor también vacía el registro de Serilog al archivo.
        _host?.Dispose();
        _instancia?.Dispose();
        base.OnExit(e);
    }

    public static HostApplicationBuilder CrearConstructor(RutasDeDatos rutas)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ContentRootPath = AppContext.BaseDirectory,
        });

        builder.Services.AddSerilog(configuracion => configuracion
            .MinimumLevel.Information()
            // EF Core registra cada consulta como información.
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .WriteTo.File(
                Path.Combine(rutas.CarpetaLogs, "ledger-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: DiasDeLogsConservados,
                formatProvider: System.Globalization.CultureInfo.InvariantCulture));

        builder.Services.AddApplication();
        builder.Services.AddInfrastructure(rutas);
        builder.Services.AddDesktop();

        return builder;
    }

    private static void AplicarCulturaDeColombia()
    {
        var colombia = CultureInfo.GetCultureInfo("es-CO");
        CultureInfo.DefaultThreadCurrentCulture = colombia;
        CultureInfo.DefaultThreadCurrentUICulture = colombia;
        Thread.CurrentThread.CurrentCulture = colombia;
        Thread.CurrentThread.CurrentUICulture = colombia;

        // Los enlaces de datos de WPF usan el idioma del elemento, no la cultura del hilo.
        var idioma = XmlLanguage.GetLanguage(colombia.IetfLanguageTag);
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(idioma));

        // Los Run son FrameworkContentElement y sin esto sus fechas salen en inglés.
        FrameworkContentElement.LanguageProperty.OverrideMetadata(
            typeof(System.Windows.Documents.TextElement), new FrameworkPropertyMetadata(idioma));
    }

    private bool ReservarInstancia(string[] argumentos)
    {
        _instancia = InstanciaUnica.Reservar(_rutas.CarpetaRaiz, argumentos);
        if (_instancia is not null)
        {
            return true;
        }

        LogYaEstabaAbierto(_logger);
        if (!InstanciaUnica.MostrarLaQueYaEstaAbierta())
        {
            MessageBox.Show(AvisosDeArranque.YaEstaAbierto, "Ledger", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        return false;
    }

    private void AvisarQueNoAbrio(Exception excepcion)
    {
        LogErrorAlIniciar(_logger, excepcion);
        MostrarError(AvisosDeArranque.NoAbrio);
    }

    private static void MostrarError(string mensaje) =>
        MessageBox.Show(mensaje, "Ledger", MessageBoxButton.OK, MessageBoxImage.Error);

    private async Task IniciarAsync(string[] argumentos)
    {
        _logger = Servicios.GetRequiredService<ILogger<App>>();
        if (!ReservarInstancia(argumentos))
        {
            Shutdown();
            return;
        }

        // Va antes de cualquier ventana, porque los recursos de la paleta no existen hasta aplicar una.
        Servicios.GetRequiredService<IAplicadorDeTema>().Aplicar(Paleta.Petroleo);
        RegistrarManejadoresDeErrores();
        string equipo = LineaDeInicio.Texto(_rutas.BytesLibres());
        LogIniciado(_logger, equipo);

        if (await PrepararBaseDeDatosAsync())
        {
            await AbrirProgramaAsync();
        }
        else
        {
            Shutdown(CodigoSalidaErrorAlIniciar);
        }
    }

    private async Task AbrirProgramaAsync()
    {
        var marca = Servicios.GetRequiredService<MarcaDelNegocio>();
        await marca.CargarAsync();
        Resources["MarcaDelNegocio"] = marca;
        if (!await EntrarAsync())
        {
            Shutdown();
            return;
        }

        AbrirVentanaPrincipal();
    }

    // Las ventanas se piden al contenedor solo cuando hacen falta, para que usen la marca que se acaba de publicar.
    private async Task<bool> EntrarAsync()
    {
        var estado = await Servicios.GetRequiredService<IServicioDeAsistente>().ObtenerEstadoAsync();
        bool entro = estado == EstadoDelAsistente.SinEmpezar
            || await Servicios.GetRequiredService<VentanaAcceso>().SolicitarAccesoAsync();
        return entro
            && (estado == EstadoDelAsistente.Completado
                || await Servicios.GetRequiredService<VentanaAsistente>().CompletarAsync(estado));
    }

    private void AbrirVentanaPrincipal()
    {
        var ventana = Servicios.GetRequiredService<MainWindow>();
        MainWindow = ventana;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        ventana.Show();
        RevisarYRespaldar();
    }

    // Es async void para que un error aquí llegue al aviso general y no cierre el programa, que ya está abierto.
    private async void RevisarYRespaldar()
    {
        RespaldarCadaDia();
        await Servicios.GetRequiredService<RevisionAlAbrir>().HacerAsync(_rutas.BytesLibres());
        await Servicios.GetRequiredService<RespaldoDelDia>().HacerSiCambioElDiaAsync();
    }

    // En muchas tiendas el programa se queda abierto días enteros.
    private void RespaldarCadaDia()
    {
        var respaldo = Servicios.GetRequiredService<RespaldoDelDia>();
        var reloj = new DispatcherTimer { Interval = CadaCuantoSeMiraElDia };
        reloj.Tick += async (_, _) => await respaldo.HacerSiCambioElDiaAsync();
        reloj.Start();
    }

    private async Task<bool> PrepararBaseDeDatosAsync()
    {
        try
        {
            await Servicios.GetRequiredService<InicializadorBaseDeDatos>().InicializarAsync();
            return true;
        }
        catch (DatosQueNoSeAbrenException ex)
        {
            LogErrorBaseDeDatos(_logger, ex);
            MessageBox.Show(ex.Message, "Ledger", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LogErrorBaseDeDatos(_logger, ex);
            MostrarError(AvisosDeArranque.ProblemaDeDisco);
            return false;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            LogErrorBaseDeDatos(_logger, ex);
            MostrarError(AvisosDeArranque.BaseQueNoAbre(_rutas.CarpetaRespaldos));
            return false;
        }
    }

    private void RegistrarManejadoresDeErrores()
    {
        DispatcherUnhandledException += AlOcurrirErrorEnInterfaz;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            LogErrorFatal(_logger, args.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            LogErrorEnSegundoPlano(_logger, args.Exception);
            args.SetObserved();
        };
    }

    private void AlOcurrirErrorEnInterfaz(object sender, DispatcherUnhandledExceptionEventArgs args)
    {
        LogErrorEnInterfaz(_logger, args.Exception);
        MostrarError(AvisoPara(args.Exception));
        args.Handled = true;
    }

    public static string AvisoPara(Exception excepcion) =>
        FalloDelDisco.EsAlGuardar(excepcion) ? AvisosDeArranque.NoSeGuardo
        : FalloDelDisco.Es(excepcion) ? AvisosDeArranque.FalloElDisco
        : AvisosDeArranque.ErrorInesperado;

    [LoggerMessage(Level = LogLevel.Information, Message = "Iniciado: {Equipo}")]
    private static partial void LogIniciado(ILogger logger, string equipo);

    [LoggerMessage(Level = LogLevel.Information, Message = "Ledger cerrado (código {Codigo})")]
    private static partial void LogCerrado(ILogger logger, int codigo);

    [LoggerMessage(Level = LogLevel.Information, Message = "Ledger ya estaba abierto con esta carpeta de datos; se mostró esa ventana")]
    private static partial void LogYaEstabaAbierto(ILogger logger);

    [LoggerMessage(Level = LogLevel.Critical, Message = "No se pudo abrir el programa")]
    private static partial void LogErrorAlIniciar(ILogger logger, Exception excepcion);

    [LoggerMessage(Level = LogLevel.Critical, Message = "No se pudo preparar la base de datos")]
    private static partial void LogErrorBaseDeDatos(ILogger logger, Exception excepcion);

    [LoggerMessage(Level = LogLevel.Critical, Message = "Error no controlado; la aplicación se cerrará")]
    private static partial void LogErrorFatal(ILogger logger, Exception? excepcion);

    [LoggerMessage(Level = LogLevel.Error, Message = "Error en una tarea en segundo plano")]
    private static partial void LogErrorEnSegundoPlano(ILogger logger, Exception excepcion);

    [LoggerMessage(Level = LogLevel.Error, Message = "Error no controlado en la interfaz")]
    private static partial void LogErrorEnInterfaz(ILogger logger, Exception excepcion);
}
