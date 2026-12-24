using System.IO;
using System.Runtime.InteropServices;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Configuracion;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;
using Ledger.Domain.Common;
using Ledger.Domain.Configuracion;
using Microsoft.Extensions.Logging;

namespace Ledger.Desktop.Ventas.Recibos;

// El recibo que se está ofreciendo: en qué formato, y copiarlo, abrirlo o mostrarlo en su carpeta. El PDF se crea al pedirlo.
public sealed partial class ReciboViewModel(
    IServicioDeRecibos recibos,
    IServicioDeConfiguracion configuracion,
    IAccionesDelSistema sistema,
    ILogger<ReciboViewModel> logger) : ObservableObject
{
    private readonly TurnoDeConsulta _turnos = new();
    private Guid? _ventaId;
    private Guid? _pagoId;

    // Ya se eligió un formato o se usó un botón: lo que diga Ajustes llega tarde.
    private bool _tocado;

    // El PDF que se espera, uno por clic. Al cambiar de recibo o de formato deja de esperarse, y otro puede empezar.
    private object? _enCurso;

    [ObservableProperty]
    public partial string Titulo { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Detalle { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Mensaje { get; private set; } = string.Empty;

    // Lo que dice Mensaje es que el PDF todavía no está.
    [ObservableProperty]
    public partial bool Creando { get; private set; }

    // Lo que dice Mensaje es que algo no se pudo hacer.
    [ObservableProperty]
    public partial bool Fallo { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsTirilla), nameof(EsMediaCarta))]
    private partial FormatoDeRecibo Formato { get; set; } = FormatoDeRecibo.Tirilla;

    public bool EsTirilla
    {
        get => Formato == FormatoDeRecibo.Tirilla;
        set => CambiarSi(value, FormatoDeRecibo.Tirilla);
    }

    public bool EsMediaCarta
    {
        get => Formato == FormatoDeRecibo.MediaCarta;
        set => CambiarSi(value, FormatoDeRecibo.MediaCarta);
    }

    public async Task MostrarAsync(Guid ventaId, Guid? pagoId, string titulo, string detalle)
    {
        Olvidar();
        int turno = _turnos.Pedir();
        (_ventaId, _pagoId, Titulo, Detalle) = (ventaId, pagoId, FormatoMoneda.SinPartir(titulo), FormatoMoneda.SinPartir(detalle));

        // Se puede usar desde ya, en tirilla: leer Ajustes solo cambia con cuál empieza.
        Formato = FormatoDeRecibo.Tirilla;
        _tocado = false;
        try
        {
            var negocio = await configuracion.ObtenerAsync();
            if (_turnos.EsVigente(turno) && !_tocado)
            {
                Formato = negocio.Recibo.Formato;
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            LogSinFormato(logger, ex);
            if (_turnos.EsVigente(turno) && !_tocado)
            {
                Decir("No se pudo leer el formato de Ajustes: el recibo sale en tirilla. Si lo prefiere, elija media carta.", fallo: true);
            }
        }
    }

    // Ya no se ofrece ninguno: lo que se estuviera creando no se copia ni se abre.
    public void Olvidar()
    {
        _turnos.Pedir();
        (_ventaId, _enCurso) = (null, null);
        Titulo = Detalle = string.Empty;
        Decir(string.Empty);
    }

    // Los botones no se apagan mientras se crea el PDF: el que se acaba de usar perdería el foco del teclado.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task CopiarAsync() => UsarElPdfAsync(
        sistema.CopiarArchivo,
        "Copiado. Péguelo en el chat con Ctrl + V.",
        _ => "No se pudo copiar: otro programa está usando el portapapeles. Intente otra vez.");

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task AbrirAsync() => UsarElPdfAsync(
        sistema.AbrirArchivo,
        "Se abrió el PDF: desde ahí lo imprime.",
        ruta => $"El PDF quedó guardado en {ruta}, pero no se pudo abrir.");

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task MostrarEnLaCarpetaAsync() => UsarElPdfAsync(
        sistema.MostrarEnLaCarpeta,
        "Se abrió la carpeta con el recibo.",
        ruta => $"El PDF quedó guardado en {ruta}, pero no se pudo abrir la carpeta.");

    private async Task UsarElPdfAsync(Action<string> usar, string exito, Func<string, string> alFallar)
    {
        // De un doble clic, solo el primero.
        if (_ventaId is not { } ventaId || _enCurso is not null)
        {
            return;
        }

        object este = new();
        (_tocado, _enCurso) = (true, este);
        Decir("Creando el recibo…", creando: true);
        try
        {
            var creado = await CrearAsync(ventaId);
            if (_enCurso == este)
            {
                Usar(creado, usar, exito, alFallar);
            }
        }
        finally
        {
            if (_enCurso == este)
            {
                _enCurso = null;
                if (Creando)
                {
                    // Un error inesperado: lo anota y lo dice el manejador general.
                    Decir(string.Empty);
                }
            }
        }
    }

    private async Task<Resultado<string>> CrearAsync(Guid ventaId)
    {
        try
        {
            return await recibos.CrearAsync(ventaId, _pagoId, Formato);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LogSinPdf(logger, ex);
            return Resultado.Fallo<string>(
                "No se pudo guardar el PDF. Si lo tiene abierto en otro programa, ciérrelo e intente otra vez. "
                + "Si no, revise que haya espacio en el disco.");
        }
    }

    private void Usar(Resultado<string> creado, Action<string> usar, string exito, Func<string, string> alFallar)
    {
        if (!creado.EsExitoso)
        {
            Decir(creado.Error!, fallo: true);
            return;
        }

        try
        {
            usar(creado.Valor);
            Decir(exito);
        }
        catch (ExternalException)
        {
            // Las de Windows: no hay con qué abrirlo (Win32Exception) o el portapapeles está ocupado (COMException).
            Decir(alFallar(creado.Valor), fallo: true);
        }
    }

    private void Decir(string mensaje, bool fallo = false, bool creando = false) =>
        (Fallo, Creando, Mensaje) = (fallo, creando, mensaje);

    partial void OnFormatoChanged(FormatoDeRecibo value)
    {
        _enCurso = null;
        Decir(string.Empty);
    }

    // Al elegir un formato, el otro botón avisa que se soltó: ese aviso no cambia nada.
    private void CambiarSi(bool elegido, FormatoDeRecibo formato)
    {
        if (elegido)
        {
            _tocado = true;
            Formato = formato;
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "No se pudo leer el formato del recibo; se ofreció en tirilla")]
    private static partial void LogSinFormato(ILogger logger, Exception excepcion);

    [LoggerMessage(Level = LogLevel.Error, Message = "No se pudo guardar el PDF del recibo")]
    private static partial void LogSinPdf(ILogger logger, Exception excepcion);
}
