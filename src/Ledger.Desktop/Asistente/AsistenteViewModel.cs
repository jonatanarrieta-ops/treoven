using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Configuracion;
using Ledger.Application.Seguridad;
using Ledger.Desktop.Ajustes;
using Ledger.Desktop.Common;
using Ledger.Domain.Configuracion;
using Wpf.Ui.Controls;

namespace Ledger.Desktop.Asistente;

public enum PasoDelAsistente
{
    Negocio,
    Contrasena,
    Codigo,
    Identidad,
    TipoDeTienda,
    Recibo,
}

public enum EstadoDelPaso
{
    Hecho,
    Actual,
    Pendiente,
}

public sealed record PasoDeLaFranja(int Numero, string Nombre, EstadoDelPaso Estado);

public sealed record OpcionDeTienda(TipoDeTienda Tipo, string Nombre, SymbolRegular Icono)
{
    public string Categorias { get; } = string.Join(", ", CategoriasIniciales.De(Tipo));
}

public sealed partial class AsistenteViewModel : ObservableObject
{
    private static readonly string[] NombresDeLosPasos =
        ["Su negocio", "Contraseña", "Logo y colores", "Tipo de tienda", "Recibo"];

    private readonly IServicioDeAcceso _acceso;
    private readonly IServicioDeAsistente _asistente;
    private readonly MarcaDelNegocio _marca;

    public AsistenteViewModel(
        IServicioDeAcceso acceso,
        IServicioDeAsistente asistente,
        MarcaDelNegocio marca,
        LogoViewModel logo,
        ColoresViewModel colores,
        DatosDelReciboViewModel recibo)
    {
        _acceso = acceso;
        _asistente = asistente;
        _marca = marca;
        Logo = logo;
        Colores = colores;
        Recibo = recibo;

        // Van en el mismo paso, donde no caben los dos avisos: queda solo el último.
        OcultarAlMostrar(logo.Aviso, colores.Aviso);
        OcultarAlMostrar(colores.Aviso, logo.Aviso);
    }

    public event EventHandler? Terminado;

    public Aviso Aviso { get; } = new();

    public LogoViewModel Logo { get; }

    public ColoresViewModel Colores { get; }

    public DatosDelReciboViewModel Recibo { get; }

    public IReadOnlyList<OpcionDeTienda> Tiendas { get; } =
    [
        new(TipoDeTienda.Ropa, "Ropa", SymbolRegular.Tag24),
        new(TipoDeTienda.Calzado, "Calzado", SymbolRegular.PersonWalking24),
        new(TipoDeTienda.RopaYCalzado, "Ropa y calzado", SymbolRegular.ShoppingBag24),
        new(TipoDeTienda.General, "General", SymbolRegular.BuildingShop24),
    ];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsNegocio), nameof(EsContrasena), nameof(EsCodigo), nameof(EsIdentidad),
        nameof(EsTipoDeTienda), nameof(EsRecibo), nameof(Numero), nameof(Pasos), nameof(Titulo), nameof(Subtitulo),
        nameof(TextoDeContinuar), nameof(TienePasoAnterior))]
    [NotifyCanExecuteChangedFor(nameof(ContinuarCommand), nameof(VolverCommand))]
    public partial PasoDelAsistente Paso { get; private set; } = PasoDelAsistente.Negocio;

    [ObservableProperty]
    public partial string NombreNegocio { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Contrasena { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Confirmacion { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Codigo { get; private set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ContinuarCommand))]
    public partial bool CodigoAnotado { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ContinuarCommand))]
    public partial OpcionDeTienda? TiendaElegida { get; set; }

    // Mientras se guarda algo no se puede volver atrás ni cerrar: la respuesta llegaría a otro paso, o a ninguno.
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(VolverCommand))]
    public partial bool Guardando { get; private set; }

    public bool EsNegocio => Paso == PasoDelAsistente.Negocio;

    public bool EsContrasena => Paso == PasoDelAsistente.Contrasena;

    public bool EsCodigo => Paso == PasoDelAsistente.Codigo;

    public bool EsIdentidad => Paso == PasoDelAsistente.Identidad;

    public bool EsTipoDeTienda => Paso == PasoDelAsistente.TipoDeTienda;

    public bool EsRecibo => Paso == PasoDelAsistente.Recibo;

    // Desde el código y desde Logo y colores no se vuelve: la contraseña ya quedó creada.
    public bool TienePasoAnterior =>
        Paso is PasoDelAsistente.Contrasena or PasoDelAsistente.TipoDeTienda or PasoDelAsistente.Recibo;

    public int Numero => Paso switch
    {
        PasoDelAsistente.Negocio => 1,
        PasoDelAsistente.Contrasena or PasoDelAsistente.Codigo => 2,
        PasoDelAsistente.Identidad => 3,
        PasoDelAsistente.TipoDeTienda => 4,
        _ => 5,
    };

    public IReadOnlyList<PasoDeLaFranja> Pasos =>
        [.. NombresDeLosPasos.Select((nombre, i) => new PasoDeLaFranja(i + 1, nombre, EstadoDe(i + 1)))];

    public string Titulo => Paso switch
    {
        PasoDelAsistente.Codigo => "Código de recuperación",
        PasoDelAsistente.Recibo => "Datos del recibo",
        _ => NombresDeLosPasos[Numero - 1],
    };

    public string Subtitulo => Paso switch
    {
        PasoDelAsistente.Negocio => "Empecemos por los datos de su negocio.",
        PasoDelAsistente.Contrasena => "Cree la contraseña con la que va a entrar al programa.",
        PasoDelAsistente.Codigo => "Anótelo antes de continuar.",
        PasoDelAsistente.Identidad => "Así se verá el programa. Podrá cambiarlo después, en Ajustes.",
        PasoDelAsistente.TipoDeTienda =>
            "Elija el que más se parezca al suyo: se crean estas categorías y podrá cambiarlas después, en Ajustes.",
        _ => "Son opcionales: puede dejarlos vacíos y llenarlos después, en Ajustes.",
    };

    // El código solo se muestra en ese paso: cerrar sin anotarlo es perderlo.
    public string? AdvertenciaAlCerrar => EsCodigo && !CodigoAnotado
        ? "Todavía no ha anotado el código de recuperación y no se volverá a mostrar. Si cierra, podrá generar otro " +
          "en Ajustes, en Seguridad."
        : null;

    public string TextoDeContinuar => EsRecibo ? "Terminar" : "Continuar";

    private bool PuedeContinuar => Paso switch
    {
        PasoDelAsistente.Codigo => CodigoAnotado,
        PasoDelAsistente.TipoDeTienda => TiendaElegida is not null,
        _ => true,
    };

    private bool PuedeVolver => TienePasoAnterior && !Guardando;

    public Task InicializarAsync(EstadoDelAsistente estado)
    {
        Paso = estado == EstadoDelAsistente.SinEmpezar ? PasoDelAsistente.Negocio : PasoDelAsistente.Identidad;
        return Colores.CargarAsync();
    }

    partial void OnPasoChanged(PasoDelAsistente value)
    {
        Aviso.Ocultar();
        Logo.Aviso.Ocultar();
        Colores.Aviso.Ocultar();
    }

    [RelayCommand(CanExecute = nameof(PuedeContinuar))]
    private async Task ContinuarAsync()
    {
        Guardando = true;
        try
        {
            switch (Paso)
            {
                case PasoDelAsistente.Negocio:
                    RevisarNombre();
                    break;
                case PasoDelAsistente.Contrasena:
                    await CrearContrasenaAsync();
                    break;
                case PasoDelAsistente.Codigo:
                    Paso = PasoDelAsistente.Identidad;
                    Codigo = string.Empty;
                    CodigoAnotado = false;
                    break;
                case PasoDelAsistente.Identidad:
                    Paso = PasoDelAsistente.TipoDeTienda;
                    break;
                case PasoDelAsistente.TipoDeTienda:
                    Paso = PasoDelAsistente.Recibo;
                    break;
                case PasoDelAsistente.Recibo:
                    await TerminarAsync();
                    break;
            }
        }
        finally
        {
            Guardando = false;
        }
    }

    [RelayCommand(CanExecute = nameof(PuedeVolver))]
    private void Volver()
    {
        LimpiarContrasenas();
        Paso = Paso switch
        {
            PasoDelAsistente.Recibo => PasoDelAsistente.TipoDeTienda,
            PasoDelAsistente.TipoDeTienda => PasoDelAsistente.Identidad,
            _ => PasoDelAsistente.Negocio,
        };
    }

    private void RevisarNombre()
    {
        // La misma regla que aplicará el caso de uso, para avisar antes de pasar al siguiente paso.
        var validacion = ConfiguracionNegocio.Crear(NombreNegocio);
        if (!validacion.EsExitoso)
        {
            Aviso.MostrarError(validacion.Error!);
            return;
        }

        Paso = PasoDelAsistente.Contrasena;
    }

    private async Task CrearContrasenaAsync()
    {
        var resultado = await _acceso.ConfigurarPrimerUsoAsync(NombreNegocio, Contrasena, Confirmacion);
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
            return;
        }

        // El código va primero: no se vuelve a mostrar, así que un error al cargar la marca no debe perderlo.
        LimpiarContrasenas();
        Codigo = resultado.Valor;
        Paso = PasoDelAsistente.Codigo;
        await _marca.CargarAsync();
    }

    private async Task TerminarAsync()
    {
        var resultado = await _asistente.TerminarAsync(TiendaElegida!.Tipo, Recibo.Leer());
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
            return;
        }

        Terminado?.Invoke(this, EventArgs.Empty);
    }

    private static void OcultarAlMostrar(Aviso mostrado, Aviso otro) =>
        mostrado.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Aviso.EstaVisible) && mostrado.EstaVisible)
            {
                otro.Ocultar();
            }
        };

    private void LimpiarContrasenas()
    {
        Contrasena = string.Empty;
        Confirmacion = string.Empty;
    }

    private EstadoDelPaso EstadoDe(int numero) =>
        numero < Numero ? EstadoDelPaso.Hecho
        : numero == Numero ? EstadoDelPaso.Actual
        : EstadoDelPaso.Pendiente;
}
