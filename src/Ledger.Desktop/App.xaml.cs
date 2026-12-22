using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using Ledger.Application;
using Ledger.Application.Configuracion;
using Ledger.Application.Respaldos;
using Ledger.Desktop.Ajustes;
using Ledger.Desktop.Asistente;
using Ledger.Desktop.Balance;
using Ledger.Desktop.Common;
using Ledger.Desktop.Compras;
using Ledger.Desktop.Gastos;
using Ledger.Desktop.Inicio;
using Ledger.Desktop.Inventario;
using Ledger.Desktop.Productos;
using Ledger.Desktop.Respaldos;
using Ledger.Desktop.Seguridad;
using Ledger.Desktop.Shell;
using Ledger.Desktop.Tema;
using Ledger.Desktop.Ventas;
using Ledger.Desktop.Ventas.Clientes;
using Ledger.Desktop.Ventas.Lista;
using Ledger.Desktop.Ventas.Vender;
using Ledger.Domain.Configuracion;
using Ledger.Infrastructure;
using Ledger.Infrastructure.Almacenamiento;
using Ledger.Infrastructure.Persistencia;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Events;
using ILogger = Microsoft.Extensions.Logging.ILogger;

namespace Ledger.Desktop;

public partial class App : System.Windows.Application
{
    private const int DiasDeLogsConservados = 15;

    private const string MensajeErrorInesperado =
        "Ocurrió un error inesperado. El detalle quedó guardado en el registro de la aplicación.\n\n" +
        "Si el problema continúa, cierre y vuelva a abrir Ledger.";

    private const string MensajeErrorBaseDeDatos =
        "No se pudo abrir la base de datos de Ledger, así que la aplicación se cerrará.\n\n" +
        "El detalle quedó guardado en el registro. Sus datos no se modificaron.";

    private const string MensajeErrorAlIniciar =
        "Ledger no pudo abrirse por un error inesperado, así que se cerrará.\n\n" +
        "El detalle quedó guardado en el registro. Sus datos no se modificaron.";

    private const string MensajeRespaldoConDanos =
        "La revisión del respaldo de hoy encontró daños en la base de datos de Ledger.\n\n" +
        "Los respaldos anteriores se conservaron. Pida ayuda técnica antes de seguir registrando datos.";

    private const int CodigoSalidaErrorAlIniciar = 1;

    private const string MensajeYaEstaAbierto = "Ledger ya está abierto. Búsquelo en la barra de tareas.";

    private readonly IHost _host;
    private readonly ILogger<App> _logger;
    private readonly RutasDeDatos _rutas;
    private InstanciaUnica? _instancia;

    public App()
    {
        AplicarCulturaDeColombia();
        _rutas = RutasDeDatos.PorDefecto();
        _host = CrearConstructor(_rutas).Build();
        _logger = _host.Services.GetRequiredService<ILogger<App>>();
    }

    // "async void" es aceptable aquí: OnStartup es un manejador de evento y sus errores se atrapan dentro.
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (!ReservarInstancia(e.Args))
        {
            Shutdown();
            return;
        }

        // Antes de cualquier ventana: hasta aplicar una paleta, sus recursos no existen.
        _host.Services.GetRequiredService<IAplicadorDeTema>().Aplicar(Paleta.Petroleo);
        RegistrarManejadoresDeErrores();
        LogIniciado(_logger);

        if (!await PrepararBaseDeDatosAsync())
        {
            Shutdown(CodigoSalidaErrorAlIniciar);
            return;
        }

        // Hasta abrir la ventana principal el programa no se cierra solo (OnExplicitShutdown): un error aquí lo dejaría
        // abierto sin ninguna ventana.
        try
        {
            var marca = _host.Services.GetRequiredService<MarcaDelNegocio>();
            await marca.CargarAsync();
            Resources["MarcaDelNegocio"] = marca;
            if (!await EntrarAsync())
            {
                Shutdown();
                return;
            }

            AbrirVentanaPrincipal();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            LogErrorAlIniciar(_logger, ex);
            MessageBox.Show(MensajeErrorAlIniciar, "Ledger", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(CodigoSalidaErrorAlIniciar);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        LogCerrado(_logger, e.ApplicationExitCode);

        // Liberar el contenedor también vacía el registro de Serilog al archivo.
        _host.Dispose();
        _instancia?.Dispose();
        base.OnExit(e);
    }

    // Público para que una prueba arme estos mismos registros sobre una carpeta temporal.
    public static HostApplicationBuilder CrearConstructor(RutasDeDatos rutas)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ContentRootPath = AppContext.BaseDirectory,
        });

        builder.Services.AddSerilog(configuracion => configuracion
            .MinimumLevel.Information()
            // Las bibliotecas de Microsoft (EF Core registra cada consulta) solo escriben advertencias y errores.
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .WriteTo.File(
                System.IO.Path.Combine(rutas.CarpetaLogs, "ledger-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: DiasDeLogsConservados,
                formatProvider: System.Globalization.CultureInfo.InvariantCulture));

        builder.Services.AddApplication();
        builder.Services.AddInfrastructure(rutas);

        builder.Services.AddTransient<VentanaAccesoViewModel>();
        builder.Services.AddTransient<VentanaAcceso>();
        builder.Services.AddTransient<AsistenteViewModel>();
        builder.Services.AddTransient<VentanaAsistente>();
        builder.Services.AddSingleton<MainWindowViewModel>();
        builder.Services.AddSingleton<MainWindow>();
        builder.Services.AddTransient<InicioViewModel>();
        builder.Services.AddTransient<InicioPage>();
        builder.Services.AddTransient<AjustesViewModel>();
        builder.Services.AddTransient<AjustesPage>();
        builder.Services.AddTransient<NegocioViewModel>();
        builder.Services.AddTransient<LogoViewModel>();
        builder.Services.AddTransient<DatosDelReciboViewModel>();
        builder.Services.AddTransient<ColoresViewModel>();
        builder.Services.AddTransient<ListasViewModel>();
        builder.Services.AddTransient<SeguridadViewModel>();
        builder.Services.AddTransient<RespaldosViewModel>();
        builder.Services.AddTransient<FichaDeProductoViewModel>();
        builder.Services.AddSingleton<ProductosViewModel>();
        builder.Services.AddTransient<ProductosPage>();
        builder.Services.AddTransient<ProductoViewModel>();
        builder.Services.AddTransient<VentanaProducto>();
        builder.Services.AddSingleton<IEditorDeProductos, EditorDeProductos>();
        builder.Services.AddTransient<KardexViewModel>();
        builder.Services.AddTransient<VentanaKardex>();
        builder.Services.AddSingleton<IVisorDeInventario, VisorDeInventario>();
        builder.Services.AddTransient<ComprasViewModel>();
        builder.Services.AddTransient<ComprasPage>();
        builder.Services.AddTransient<NuevaCompraViewModel>();
        builder.Services.AddTransient<VentanaNuevaCompra>();
        builder.Services.AddTransient<DetalleCompraViewModel>();
        builder.Services.AddTransient<VentanaDetalleCompra>();
        builder.Services.AddSingleton<IVentanasDeCompras, VentanasDeCompras>();
        // Uno solo mientras el programa esté abierto: guarda la venta a medias al ir a otra pantalla.
        builder.Services.AddSingleton<VenderViewModel>();
        builder.Services.AddTransient<VenderPage>();
        builder.Services.AddTransient<DetalleVentaViewModel>();
        builder.Services.AddTransient<VentasViewModel>();
        builder.Services.AddTransient<VentasPage>();
        builder.Services.AddSingleton<VentaPorAbrir>();
        builder.Services.AddTransient<EditorDeClienteViewModel>();
        builder.Services.AddTransient<ClientesViewModel>();
        builder.Services.AddTransient<ClientesPage>();
        builder.Services.AddSingleton<INavegador, Navegador>();
        builder.Services.AddTransient<GastosViewModel>();
        builder.Services.AddTransient<GastosPage>();
        builder.Services.AddTransient<BalanceViewModel>();
        builder.Services.AddTransient<BalancePage>();
        builder.Services.AddSingleton<IDialogos, Dialogos>();
        builder.Services.AddSingleton<IAccionesDelSistema, AccionesDelSistema>();
        builder.Services.AddSingleton<MarcaDelNegocio>();
        builder.Services.AddSingleton<IAplicadorDeTema, AplicadorDeTema>();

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

        // Los Run dentro de un texto son FrameworkContentElement: sin esto sus fechas salían en inglés.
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
            MessageBox.Show(MensajeYaEstaAbierto, "Ledger", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        return false;
    }

    // Falso si se cerró la ventana de acceso sin entrar, o el asistente sin terminar. Las ventanas se piden al contenedor
    // solo cuando hacen falta: usan la marca que se acaba de publicar.
    private async Task<bool> EntrarAsync()
    {
        var estado = await _host.Services.GetRequiredService<IServicioDeAsistente>().ObtenerEstadoAsync();
        bool entro = estado == EstadoDelAsistente.SinEmpezar
            || await _host.Services.GetRequiredService<VentanaAcceso>().SolicitarAccesoAsync();
        return entro
            && (estado == EstadoDelAsistente.Completado
                || await _host.Services.GetRequiredService<VentanaAsistente>().CompletarAsync(estado));
    }

    private void AbrirVentanaPrincipal()
    {
        var ventana = _host.Services.GetRequiredService<MainWindow>();
        MainWindow = ventana;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        ventana.Show();
        _ = Task.Run(CrearRespaldoAutomaticoAsync);
    }

    // En segundo plano para no demorar la entrada. Si falla queda en el registro y se intenta la próxima vez que se abra.
    private async Task CrearRespaldoAutomaticoAsync()
    {
        try
        {
            var resultado = await _host.Services.GetRequiredService<IServicioDeRespaldos>().CrearAutomaticoSiFaltaAsync();
            if (!resultado.EsExitoso)
            {
                LogRespaldoAutomaticoConDanos(_logger);
                await Dispatcher.InvokeAsync(() =>
                    MessageBox.Show(MensajeRespaldoConDanos, "Ledger", MessageBoxButton.OK, MessageBoxImage.Warning));
            }
            else if (resultado.Valor)
            {
                LogRespaldoAutomatico(_logger);
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            LogErrorRespaldoAutomatico(_logger, ex);
        }
    }

    private async Task<bool> PrepararBaseDeDatosAsync()
    {
        try
        {
            await _host.Services.GetRequiredService<InicializadorBaseDeDatos>().InicializarAsync();
            return true;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            LogErrorBaseDeDatos(_logger, ex);
            MessageBox.Show(MensajeErrorBaseDeDatos, "Ledger", MessageBoxButton.OK, MessageBoxImage.Error);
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
        MessageBox.Show(MensajeErrorInesperado, "Ledger", MessageBoxButton.OK, MessageBoxImage.Error);
        args.Handled = true;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Ledger iniciado")]
    private static partial void LogIniciado(ILogger logger);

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

    [LoggerMessage(Level = LogLevel.Information, Message = "Respaldo automático del día creado")]
    private static partial void LogRespaldoAutomatico(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "El respaldo automático del día no pasó la revisión de integridad; no se borró ninguno anterior")]
    private static partial void LogRespaldoAutomaticoConDanos(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "No se pudo crear el respaldo automático")]
    private static partial void LogErrorRespaldoAutomatico(ILogger logger, Exception excepcion);

    [LoggerMessage(Level = LogLevel.Error, Message = "Error no controlado en la interfaz")]
    private static partial void LogErrorEnInterfaz(ILogger logger, Exception excepcion);
}
