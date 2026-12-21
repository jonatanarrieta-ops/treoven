using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Seguridad;
using Ledger.Desktop.Common;
using Ledger.Domain.Configuracion;

namespace Ledger.Desktop.Seguridad;

public enum PasoDeAcceso
{
    NombreNegocio,
    CrearContrasena,
    MostrarCodigo,
    IniciarSesion,
    Recuperar,
}

public sealed partial class VentanaAccesoViewModel(IServicioDeAcceso servicio) : ObservableObject
{
    public event EventHandler? AccesoConcedido;

    public Aviso Aviso { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsNombreNegocio), nameof(EsCrearContrasena), nameof(EsMostrarCodigo),
        nameof(EsIniciarSesion), nameof(EsRecuperar), nameof(Subtitulo))]
    public partial PasoDeAcceso Paso { get; set; } = PasoDeAcceso.IniciarSesion;

    [ObservableProperty]
    public partial string NombreNegocio { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Contrasena { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Confirmacion { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CodigoEscrito { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CodigoMostrado { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EntrarCommand))]
    public partial bool CodigoAnotado { get; set; }

    public bool EsNombreNegocio => Paso == PasoDeAcceso.NombreNegocio;

    public bool EsCrearContrasena => Paso == PasoDeAcceso.CrearContrasena;

    public bool EsMostrarCodigo => Paso == PasoDeAcceso.MostrarCodigo;

    public bool EsIniciarSesion => Paso == PasoDeAcceso.IniciarSesion;

    public bool EsRecuperar => Paso == PasoDeAcceso.Recuperar;

    public string Subtitulo => Paso switch
    {
        PasoDeAcceso.NombreNegocio => "Bienvenida. Empecemos por los datos de su negocio.",
        PasoDeAcceso.CrearContrasena => "Cree la contraseña con la que va a entrar al sistema.",
        PasoDeAcceso.MostrarCodigo => "Anote su código de recuperación.",
        PasoDeAcceso.Recuperar => "Cree una contraseña nueva con su código de recuperación.",
        _ => "Escriba su contraseña para entrar.",
    };

    public async Task InicializarAsync() =>
        Paso = await servicio.ObtenerEstadoAsync() == EstadoDeAcceso.RequierePrimerUso
            ? PasoDeAcceso.NombreNegocio
            : PasoDeAcceso.IniciarSesion;

    partial void OnPasoChanged(PasoDeAcceso value) => Aviso.Ocultar();

    [RelayCommand]
    private void Continuar()
    {
        // La misma regla que aplicará el caso de uso, para avisar antes de pasar al siguiente paso.
        var validacion = ConfiguracionNegocio.Crear(NombreNegocio);
        if (!validacion.EsExitoso)
        {
            Aviso.MostrarError(validacion.Error!);
            return;
        }

        Paso = PasoDeAcceso.CrearContrasena;
    }

    [RelayCommand]
    private async Task CrearAccesoAsync()
    {
        var resultado = await servicio.ConfigurarPrimerUsoAsync(NombreNegocio, Contrasena, Confirmacion);
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
            return;
        }

        MostrarCodigo(resultado.Valor);
    }

    [RelayCommand]
    private async Task IniciarSesionAsync()
    {
        var resultado = await servicio.IniciarSesionAsync(Contrasena);
        if (!resultado.EsExitoso)
        {
            Contrasena = string.Empty;
            Aviso.MostrarError(resultado.Error!);
            return;
        }

        LimpiarSecretos();
        AccesoConcedido?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private async Task RecuperarAsync()
    {
        var resultado = await servicio.RecuperarAccesoAsync(CodigoEscrito, Contrasena, Confirmacion);
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
            return;
        }

        MostrarCodigo(resultado.Valor);
        Aviso.MostrarAdvertencia("Su contraseña cambió. El código anterior ya no sirve: anote este nuevo.");
    }

    [RelayCommand(CanExecute = nameof(CodigoAnotado))]
    private void Entrar()
    {
        CodigoMostrado = string.Empty;
        AccesoConcedido?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void OlvideContrasena()
    {
        LimpiarSecretos();
        Paso = PasoDeAcceso.Recuperar;
    }

    [RelayCommand]
    private void Volver()
    {
        LimpiarSecretos();
        Paso = Paso == PasoDeAcceso.CrearContrasena ? PasoDeAcceso.NombreNegocio : PasoDeAcceso.IniciarSesion;
    }

    private void MostrarCodigo(string codigo)
    {
        LimpiarSecretos();
        CodigoMostrado = codigo;
        CodigoAnotado = false;
        Paso = PasoDeAcceso.MostrarCodigo;
    }

    private void LimpiarSecretos()
    {
        Contrasena = string.Empty;
        Confirmacion = string.Empty;
        CodigoEscrito = string.Empty;
    }
}
