using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Gastos;
using Ledger.Desktop.Common;
using Ledger.Domain.Common;
using Ledger.Domain.Gastos;
using ProveedorDelGasto = Ledger.Domain.Compras.Proveedor;

namespace Ledger.Desktop.Gastos;

public enum CampoDeGasto
{
    Concepto,
    Valor,
    Fecha,
    Proveedor,
    Guardar,
}

// Panel derecho de "Gastos": uno nuevo, uno fijo que falta por registrar o la corrección de uno ya registrado.
public sealed partial class FormularioDeGastoViewModel : ObservableObject
{
    private readonly IServicioDeGastos _servicio;
    private readonly IDialogos _dialogos;
    private readonly TimeProvider _reloj;
    private readonly SegundoToque _segundoToque;
    private Contenido _sinCambios;

    public FormularioDeGastoViewModel(IServicioDeGastos servicio, IDialogos dialogos, TimeProvider reloj)
    {
        _servicio = servicio;
        _dialogos = dialogos;
        _reloj = reloj;
        _segundoToque = new SegundoToque(reloj);
        Vaciar();
    }

    // Se guardó o se eliminó uno: las listas y los totales deben refrescarse.
    public event EventHandler? Cambio;

    // El dato que no deja guardar o desde dónde seguir escribiendo.
    public event EventHandler<CampoDeGasto>? CampoPorEnfocar;

    public Aviso Aviso { get; } = new();

    // Los ya usados, para sugerirlos al escribir.
    public ObservableCollection<string> Conceptos { get; } = [];

    public ObservableCollection<string> Proveedores { get; } = [];

    // El que se corrige; nulo si lo escrito es un gasto nuevo.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Editando), nameof(Titulo), nameof(TextoDeGuardar), nameof(PistaDeCaja), nameof(PuedeCancelar))]
    public partial GastoResumen? Gasto { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PistaDeConcepto))]
    public partial bool EsFijo { get; set; }

    [ObservableProperty]
    public partial string Concepto { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Valor { get; set; } = string.Empty;

    [ObservableProperty]
    public partial DateTime? Fecha { get; set; }

    [ObservableProperty]
    public partial string Proveedor { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Nota { get; set; } = string.Empty;

    // Con el formulario abierto puede pasar la medianoche: al tocar la casilla, la pista se vuelve a leer.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PistaDeCaja))]
    public partial bool DeCaja { get; set; }

    // Mientras se guarda o se elimina no se cambia nada: se vería, pero no quedaría guardado.
    [ObservableProperty]
    public partial bool Ocupado { get; private set; }

    public bool Editando => Gasto is not null;

    public string Titulo => Editando ? "Corregir gasto" : "Nuevo gasto";

    public string TextoDeGuardar => Editando ? "Guardar" : "Guardar gasto";

    public string PistaDeConcepto => EsFijo ? "Arriendo, luz, internet…" : "Bolsas, publicidad…";

    // La caja que cambia es la del día en que se registró, aunque el gasto tenga otra fecha (ADR-0013).
    public string PistaDeCaja => Gasto is { } gasto && gasto.Registrado.Date != _reloj.GetLocalNow().Date
        ? "Cambia la cuenta del día en que lo registró, no la de hoy."
        : "Se resta de lo que debe haber hoy en el cajón.";

    // Lo que no escribió quien usa el programa se quita con un solo botón.
    public bool PuedeCancelar => Editando || EsPropuesto;

    // Cambiar solo el tipo, la fecha o la casilla de la caja de uno nuevo no es haber escrito algo.
    public bool HayCambios => EnPantalla != _sinCambios && (Editando || !EnBlanco);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PuedeCancelar))]
    private partial bool EsPropuesto { get; set; }

    private bool EnBlanco => string.IsNullOrWhiteSpace(Concepto + Valor + Proveedor + Nota);

    private Contenido EnPantalla => new(EsFijo, Concepto, Valor, Fecha, Proveedor, Nota, DeCaja);

    // Las listas de sugerencias borran lo escrito si se cambian mientras se escribe.
    public async Task CargarSugerenciasAsync()
    {
        var conceptos = await _servicio.ListarConceptosAsync();
        var proveedores = await _servicio.ListarProveedoresAsync();
        var (concepto, proveedor) = (Concepto, Proveedor);
        Conceptos.Reemplazar(conceptos);
        Proveedores.Reemplazar(proveedores.Select(p => p.Nombre));
        (Concepto, Proveedor) = (concepto, proveedor);
    }

    // Pregunta antes de perder lo que se estaba escribiendo. El mismo que ya se corrige se deja como está.
    public async Task CorregirAsync(GastoResumen gasto)
    {
        ArgumentNullException.ThrowIfNull(gasto);
        if (gasto.Id != Gasto?.Id && await PuedeReemplazarseAsync())
        {
            Poner(Contenido.De(gasto), gasto);
        }
    }

    // No guarda nada: llena un gasto nuevo con lo del mes pasado, para revisar el valor.
    public async Task ProponerAsync(FijoQueFalta fijo)
    {
        ArgumentNullException.ThrowIfNull(fijo);
        if (await PuedeReemplazarseAsync())
        {
            Poner(Contenido.De(fijo), gasto: null, propuesto: true);
            CampoPorEnfocar?.Invoke(this, CampoDeGasto.Valor);
        }
    }

    // La lista se volvió a leer: el que se corregía se suelta si ya no está en ella, salvo que tenga algo sin guardar.
    public void Refrescar(IReadOnlyList<GastoResumen> gastos)
    {
        if (Gasto is { } gasto && !HayCambios && gastos.All(g => g.Id != gasto.Id))
        {
            Vaciar();
        }
    }

    // Guardar con la fecha de antes sería guardar otra cosa que la que se escribió.
    public void AvisarFechaNoEntendida()
    {
        Fecha = null;
        Aviso.MostrarError(FechasEnTexto.NoEntendida);
    }

    partial void OnEsFijoChanged(bool value) => Aviso.Ocultar();

    partial void OnConceptoChanged(string value) => Aviso.Ocultar();

    partial void OnValorChanged(string value) => Aviso.Ocultar();

    partial void OnFechaChanged(DateTime? value) => Aviso.Ocultar();

    partial void OnProveedorChanged(string value) => Aviso.Ocultar();

    partial void OnNotaChanged(string value) => Aviso.Ocultar();

    partial void OnDeCajaChanged(bool value) => Aviso.Ocultar();

    [RelayCommand]
    private void Cancelar()
    {
        Vaciar();
        CampoPorEnfocar?.Invoke(this, CampoDeGasto.Concepto);
    }

    // Con ejecuciones a la vez, el botón ya sirve cuando se le devuelve el cursor. La segunda la detiene Ocupado.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task GuardarAsync()
    {
        if (Ocupado || (_segundoToque.PuedeSer && !Editando && EnBlanco))
        {
            return;
        }

        if (BuscarError() is var (campo, error))
        {
            Aviso.MostrarError(error);
            CampoPorEnfocar?.Invoke(this, campo);
            return;
        }

        FormatoMoneda.TryInterpretar(Valor, out decimal valor);
        var datos = new GastoEditado(
            EsFijo ? TipoGasto.Fijo : TipoGasto.Variable, Concepto, DateOnly.FromDateTime(Fecha!.Value), valor, Proveedor, Nota,
            DeCaja);
        if (Gasto is { } gasto)
        {
            await AplicarAsync(() => _servicio.EditarAsync(gasto.Id, datos), "Gasto corregido.");
        }
        else
        {
            await AplicarAsync(
                async () => await _servicio.CrearAsync(datos),
                $"Gasto registrado: {Concepto.Trim()} por {FormatoMoneda.Formatear(valor)}.");
        }
    }

    [RelayCommand]
    private async Task EliminarAsync()
    {
        if (Gasto is { } gasto
            && await _dialogos.ConfirmarAsync(
                "Eliminar gasto",
                $"¿Eliminar \"{gasto.Concepto}\" de {FormatoMoneda.Formatear(gasto.Valor)} del {gasto.Fecha:d}?",
                "Eliminar"))
        {
            await AplicarAsync(() => _servicio.EliminarAsync(gasto.Id), "Gasto eliminado.");
        }
    }

    // Lo guardado se da por hecho antes de refrescar las listas: si esa lectura falla, no se puede repetir.
    private async Task AplicarAsync(Func<Task<Resultado>> accion, string exito)
    {
        Resultado? resultado = null;
        Ocupado = true;
        try
        {
            resultado = await accion();
        }
        finally
        {
            Ocupado = false;
            if (resultado is null)
            {
                CampoPorEnfocar?.Invoke(this, CampoDeGasto.Guardar);
            }
        }

        // Si el gasto ya no existe, insistir daría siempre el mismo error: también se suelta y se refrescan las listas.
        if (!resultado.EsExitoso && resultado.Error != ServicioDeGastos.GastoNoExiste)
        {
            Aviso.MostrarError(resultado.Error!);
            CampoPorEnfocar?.Invoke(this, CampoDeGasto.Guardar);
            return;
        }

        _segundoToque.AnotarGuardado();
        Vaciar();
        if (resultado.EsExitoso)
        {
            Aviso.MostrarExito(exito);
        }
        else
        {
            Aviso.MostrarError(resultado.Error!);
        }

        CampoPorEnfocar?.Invoke(this, CampoDeGasto.Concepto);
        Cambio?.Invoke(this, EventArgs.Empty);
    }

    // El primer dato que no deja guardar, en el orden en que se ven.
    private (CampoDeGasto Campo, string Error)? BuscarError()
    {
        if (Domain.Gastos.Gasto.RevisarConcepto(Concepto).Error is { } delConcepto)
        {
            return (CampoDeGasto.Concepto, delConcepto);
        }

        string? delValor = FormatoMoneda.TryInterpretar(Valor, out decimal valor)
            ? Domain.Gastos.Gasto.RevisarValor(Money.De(valor)).Error
            : "Escriba el valor del gasto, por ejemplo 95.000.";
        if (delValor is not null)
        {
            return (CampoDeGasto.Valor, delValor);
        }

        if (Fecha is null)
        {
            return (CampoDeGasto.Fecha, "Elija la fecha del gasto.");
        }

        return !string.IsNullOrWhiteSpace(Proveedor) && ProveedorDelGasto.Crear(Proveedor, contacto: null).Error is { } delProveedor
            ? (CampoDeGasto.Proveedor, delProveedor)
            : null;
    }

    private async Task<bool> PuedeReemplazarseAsync() => !Ocupado
        && (!HayCambios || await _dialogos.ConfirmarAsync(
            "Descartar cambios",
            Editando
                ? $"¿Descartar los cambios de \"{Gasto!.Concepto}\"? Lo que escribió no se guardará."
                : "¿Descartar el gasto que está escribiendo? Todavía no se ha guardado.",
            "Descartar"));

    private void Vaciar() => Poner(Contenido.Nuevo(_reloj.GetLocalNow().Date), gasto: null);

    private void Poner(Contenido contenido, GastoResumen? gasto, bool propuesto = false)
    {
        (EsFijo, Concepto, Valor, Fecha, Proveedor, Nota, DeCaja) = contenido;
        Gasto = gasto;
        EsPropuesto = propuesto;
        _sinCambios = contenido;
        Aviso.Ocultar();
    }

    private readonly record struct Contenido(
        bool EsFijo, string Concepto, string Valor, DateTime? Fecha, string Proveedor, string Nota, bool DeCaja)
    {
        public static Contenido Nuevo(DateTime hoy) =>
            new(false, string.Empty, string.Empty, hoy, string.Empty, string.Empty, DeCaja: false);

        public static Contenido De(GastoResumen gasto) =>
            De(gasto.Tipo == TipoGasto.Fijo, gasto.Concepto, gasto.Valor, gasto.Fecha, gasto.Proveedor, gasto.Nota, gasto.DeCaja);

        public static Contenido De(FijoQueFalta fijo) =>
            De(true, fijo.Concepto, fijo.Valor, fijo.Fecha, fijo.Proveedor, fijo.Nota, deCaja: false);

        private static Contenido De(
            bool esFijo, string concepto, decimal valor, DateOnly fecha, string? proveedor, string? nota, bool deCaja) => new(
            esFijo, concepto, FormatoMoneda.ParaEditar(valor), fecha.ToDateTime(TimeOnly.MinValue), proveedor ?? string.Empty,
            nota ?? string.Empty, deCaja);
    }
}
