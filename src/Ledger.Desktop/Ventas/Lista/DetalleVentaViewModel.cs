using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Productos;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;
using Ledger.Domain.Ventas;

namespace Ledger.Desktop.Ventas.Lista;

public enum FormularioDeVenta
{
    Ninguno,
    Abono,
    Correccion,
    Anulacion,
}

public sealed record LineaConImagen(LineaVendida Linea, string? RutaMiniatura, string? RutaImagen);

// Panel derecho de "Ventas": la venta elegida. Lo que se puede hacer con ella está en DetalleVentaViewModel.Acciones.cs.
public sealed partial class DetalleVentaViewModel(
    IServicioDeConsultaDeVentas consulta,
    IServicioDeVentas ventas,
    IServicioDeCobros cobros,
    IAlmacenDeImagenes imagenes,
    IDialogos dialogos,
    TimeProvider reloj) : ObservableObject
{
    private readonly TurnoDeConsulta _turnos = new();
    private bool _opcionesCargadas;
    private bool _fechaNoEntendida;

    // Algo cambió en la venta: la lista y los totales deben refrescarse.
    public event EventHandler? Cambio;

    // La última que se pidió ver. La que se ve es Venta: mientras se lee la pedida, son distintas.
    public Guid? VentaPedida { get; private set; }

    public Aviso Aviso { get; } = new();

    public CorreccionDeVentaViewModel Correccion { get; } = new();

    public ObservableCollection<LineaConImagen> Lineas { get; } = [];

    public ObservableCollection<HitoDePago> Hitos { get; } = [];

    public ObservableCollection<OpcionDeLista> MetodosPago { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(HayVenta), nameof(Titulo), nameof(Comprador), nameof(Momento), nameof(PuedeCobrar), nameof(PuedeModificar),
        nameof(EsCreditoModificable), nameof(Bruto), nameof(HayComision), nameof(TextoComision), nameof(ComisionValor),
        nameof(Neto), nameof(Avance), nameof(Pagado), nameof(Falta), nameof(TextoSaldar), nameof(MomentoDeAnulacion))]
    public partial VentaDetalle? Venta { get; private set; }

    [ObservableProperty]
    public partial FormularioDeVenta Abierto { get; private set; }

    [ObservableProperty]
    public partial string MontoAbono { get; set; } = string.Empty;

    [ObservableProperty]
    public partial OpcionDeLista? MetodoAbono { get; set; }

    [ObservableProperty]
    public partial DateTime? FechaAbono { get; set; }

    [ObservableProperty]
    public partial string MotivoAnulacion { get; set; } = string.Empty;

    public bool HayVenta => Venta is not null;

    public string Titulo => Venta is null ? string.Empty
        : string.IsNullOrWhiteSpace(Venta.Contacto) ? $"Venta N° {Venta.Numero}"
        : $"Venta N° {Venta.Numero} · {Venta.Contacto}";

    public string Comprador => Venta?.Cliente ?? FilaDeVenta.SinCliente;

    public string Momento => Venta is null ? string.Empty
        : $"{FechasEnTexto.Momento(Venta.Fecha, Hoy)} · {Venta.Canal} · "
            + (Venta.Condicion == CondicionDePago.Credito ? "a crédito" : "de contado");

    public string MomentoDeAnulacion =>
        Venta?.FechaAnulacion is { } fecha ? $"Anulada · {FechasEnTexto.Momento(fecha, Hoy)}" : string.Empty;

    public bool PuedeCobrar => Venta is { Anulada: false, Saldo: > 0 };

    public bool PuedeModificar => Venta is { Anulada: false };

    public bool EsCreditoModificable => PuedeModificar && Venta!.Condicion == CondicionDePago.Credito;

    public string Bruto => FormatoMoneda.Formatear(Venta?.Bruto ?? 0m);

    public bool HayComision => Venta is { PorcentajeComision: > 0 };

    public string TextoComision =>
        $"Comisión ({(Venta?.PorcentajeComision ?? 0m).ToString("0.##", CultureInfo.CurrentCulture)} %)";

    public string ComisionValor => FormatoMoneda.Formatear(Venta?.Comision ?? 0m);

    public string Neto => FormatoMoneda.Formatear(Venta?.Neto ?? 0m);

    // Hacia abajo: mientras deba un peso no llega a 100.
    public int Avance => Venta is { Bruto: > 0 } venta ? (int)Math.Floor(venta.Abonado * 100 / venta.Bruto) : 100;

    public string Pagado => $"Pagado {FormatoMoneda.Formatear(Venta?.Abonado ?? 0m)}";

    public string Falta => $"Falta {FormatoMoneda.Formatear(Venta?.Saldo ?? 0m)}";

    public string TextoSaldar => $"Saldar {FormatoMoneda.Formatear(Venta?.Saldo ?? 0m)}";

    private DateOnly Hoy => DateOnly.FromDateTime(reloj.GetLocalNow().Date);

    public async Task CargarAsync(Guid? ventaId)
    {
        int turno = _turnos.Pedir();
        VentaPedida = ventaId;
        if (ventaId is not Guid id)
        {
            // El aviso se queda: al saldar con el filtro "Deben", la venta sale de la lista y es lo único que lo confirma.
            Mostrar(null);
            return;
        }

        Aviso.Ocultar();
        await CargarOpcionesAsync(turno);
        var venta = await consulta.ObtenerDetalleAsync(id);
        if (_turnos.EsVigente(turno))
        {
            Mostrar(venta);
        }
    }

    // El campo de fecha descarta lo que no entiende y vuelve a la anterior: sin esto el abono quedaría con otra fecha.
    public void AvisarFechaNoEntendida() => _fechaNoEntendida = true;

    partial void OnFechaAbonoChanged(DateTime? value) => _fechaNoEntendida = false;

    // Cerrar un formulario, o abrir otro, descarta lo que tenía escrito.
    [RelayCommand]
    private void Abrir(FormularioDeVenta formulario)
    {
        if (Venta is not { } venta)
        {
            return;
        }

        Aviso.Ocultar();
        VaciarFormularios(venta);
        Abierto = Abierto == formulario ? FormularioDeVenta.Ninguno : formulario;
    }

    private async Task CargarOpcionesAsync(int turno)
    {
        if (_opcionesCargadas)
        {
            return;
        }

        var opciones = await ventas.ObtenerOpcionesAsync();
        if (!_turnos.EsVigente(turno))
        {
            return;
        }

        MetodosPago.Reemplazar(opciones.MetodosPago);
        Correccion.MostrarOpciones(opciones);
        _opcionesCargadas = true;
    }

    private void Mostrar(VentaDetalle? venta)
    {
        // Guardar la comisión no borra lo que se estaba cambiando en los datos, ni al revés.
        bool sigueCorrigiendo = venta is { Anulada: false } && venta.Id == Venta?.Id
            && Abierto == FormularioDeVenta.Correccion && Correccion.TieneCambios;
        Venta = venta;
        Lineas.Reemplazar(venta?.Lineas.Select(CrearLinea) ?? []);
        Hitos.Reemplazar(venta is null ? [] : HitoDePago.De(venta, Hoy));
        if (sigueCorrigiendo)
        {
            return;
        }

        Abierto = FormularioDeVenta.Ninguno;
        if (venta is not null)
        {
            VaciarFormularios(venta);
        }
    }

    private LineaConImagen CrearLinea(LineaVendida linea) => new(
        linea,
        linea.ImagenId is null ? null : imagenes.RutaMiniatura(linea.ImagenId),
        linea.ImagenId is null ? null : imagenes.RutaDetalle(linea.ImagenId));

    private void VaciarFormularios(VentaDetalle venta)
    {
        MontoAbono = string.Empty;
        MetodoAbono = MetodosPago.FirstOrDefault();
        FechaAbono = reloj.GetLocalNow().Date;
        _fechaNoEntendida = false;
        MotivoAnulacion = string.Empty;
        Correccion.Empezar(venta);
    }
}
