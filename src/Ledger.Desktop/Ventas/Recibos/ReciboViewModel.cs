using System.IO;
using System.Runtime.InteropServices;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Configuracion;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;
using Ledger.Domain.Common;
using Ledger.Domain.Configuracion;

namespace Ledger.Desktop.Ventas.Recibos;

// El recibo que se está ofreciendo: en qué formato, y copiarlo, abrirlo o mostrarlo en su carpeta. El PDF se crea al pedirlo.
public sealed partial class ReciboViewModel(
    IServicioDeRecibos recibos, IServicioDeConfiguracion configuracion, IAccionesDelSistema sistema) : ObservableObject
{
    private readonly TurnoDeConsulta _turnos = new();
    private int _turno;
    private Guid _ventaId;
    private Guid? _pagoId;
    private bool _listo;
    private bool _ocupado;

    [ObservableProperty]
    public partial string Titulo { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Detalle { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Mensaje { get; private set; } = string.Empty;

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
        int turno = _turno;
        (_ventaId, _pagoId, Titulo, Detalle) = (ventaId, pagoId, FormatoMoneda.SinPartir(titulo), FormatoMoneda.SinPartir(detalle));
        var negocio = await configuracion.ObtenerAsync();
        if (_turnos.EsVigente(turno))
        {
            Formato = negocio.Recibo.Formato;
            _listo = true;
        }
    }

    // Ya no se ofrece ninguno: lo que se estuviera creando no se copia ni se abre.
    public void Olvidar()
    {
        _turno = _turnos.Pedir();
        _listo = false;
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
        if (!_listo || _ocupado)
        {
            return;
        }

        var (turno, formato) = (_turno, Formato);
        _ocupado = true;
        Decir(string.Empty);
        try
        {
            var creado = await CrearAsync(formato);

            // Mientras se creaba se pasó a otro recibo o a otro formato: este ya no es el que se ve.
            if (_turnos.EsVigente(turno) && Formato == formato)
            {
                Usar(creado, usar, exito, alFallar);
            }
        }
        finally
        {
            _ocupado = false;
        }
    }

    private async Task<Resultado<string>> CrearAsync(FormatoDeRecibo formato)
    {
        try
        {
            return await recibos.CrearAsync(_ventaId, _pagoId, formato);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Resultado.Fallo<string>(
                "No se pudo guardar el PDF. Si lo tiene abierto en otro programa, ciérrelo e intente otra vez.");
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

    private void Decir(string mensaje, bool fallo = false) => (Fallo, Mensaje) = (fallo, mensaje);

    partial void OnFormatoChanged(FormatoDeRecibo value) => Decir(string.Empty);

    // Al elegir un formato, el otro botón avisa que se soltó: ese aviso no cambia nada.
    private void CambiarSi(bool elegido, FormatoDeRecibo formato)
    {
        if (elegido)
        {
            Formato = formato;
        }
    }
}
