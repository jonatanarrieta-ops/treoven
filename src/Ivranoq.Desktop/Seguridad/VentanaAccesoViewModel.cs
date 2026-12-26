using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ivranoq.Application.Seguridad;
using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Seguridad;

public enum PasoDeAcceso
{
    IniciarSesion,
    Recuperar,
    MostrarCodigo,
}

public sealed partial class VentanaAccesoViewModel(IServicioDeAcceso servicio) : ObservableObject
{
    public event EventHandler? AccesoConcedido;

    public Aviso Aviso { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(EsIniciarSesion), nameof(EsRecuperar), nameof(EsMostrarCodigo), nameof(Subtitulo))]
    public partial PasoDeAcceso Paso { get; private set; } = PasoDeAcceso.IniciarSesion;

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

    public bool EsIniciarSesion => Paso == PasoDeAcceso.IniciarSesion;

    public bool EsRecuperar => Paso == PasoDeAcceso.Recuperar;

    public bool EsMostrarCodigo => Paso == PasoDeAcceso.MostrarCodigo;

    public string Subtitulo => Paso switch
    {
        PasoDeAcceso.MostrarCodigo => "Anote su código de recuperación.",
        PasoDeAcceso.Recuperar => "Cree una contraseña nueva con su código de recuperación.",
        _ => "Escriba su contraseña para entrar.",
    };

    public string? AdvertenciaAlCerrar =>
        EsMostrarCodigo && !CodigoAnotado ? CodigoDeRecuperacion.AdvertenciaSinAnotar : null;

    partial void OnPasoChanged(PasoDeAcceso value) => Aviso.Ocultar();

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
        Paso = PasoDeAcceso.IniciarSesion;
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
