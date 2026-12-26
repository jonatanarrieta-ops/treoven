using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Treoven.Application.Productos;
using Treoven.Application.Ventas;
using Treoven.Desktop.Common;
using Treoven.Desktop.Ventas.Recibos;
using Treoven.Domain.Ventas;
using Wpf.Ui.Controls;

namespace Treoven.Desktop.Ventas.Lista;

// Cada acción toma la venta que se ve al empezar y la conserva hasta el final, aunque mientras tanto se elija otra.
public sealed partial class DetalleVentaViewModel : ObservableObject
{
    private readonly IServicioDeConsultaDeVentas _consulta;
    private readonly IServicioDeVentas _ventas;
    private readonly IServicioDeCobros _cobros;
    private readonly IAlmacenDeImagenes _imagenes;
    private readonly IDialogos _dialogos;
    private readonly TimeProvider _reloj;
    private readonly TurnoDeConsulta _turnos = new();
    private bool _opcionesCargadas;

    public DetalleVentaViewModel(
        IServicioDeConsultaDeVentas consulta,
        IServicioDeVentas ventas,
        IServicioDeCobros cobros,
        IAlmacenDeImagenes imagenes,
        IDialogos dialogos,
        ReciboViewModel recibo,
        TimeProvider reloj)
    {
        _consulta = consulta;
        _ventas = ventas;
        _cobros = cobros;
        _imagenes = imagenes;
        _dialogos = dialogos;
        _reloj = reloj;
        Formularios = new FormulariosDeVentaViewModel(recibo, reloj);
        Formularios.PropertyChanged += AlCambiarLosFormularios;
    }

    public event EventHandler<CambioDeVenta>? Cambio;

    // Es la última que se pidió ver. Mientras se lee, Venta sigue siendo la anterior.
    public Guid? VentaPedida { get; private set; }

    public Aviso Aviso { get; } = new();

    public FormulariosDeVentaViewModel Formularios { get; }

    public ObservableCollection<LineaConImagen> Lineas { get; } = [];

    public ObservableCollection<HitoDePago> Hitos { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(HayVenta), nameof(Textos), nameof(PuedeCobrar), nameof(PuedeModificar), nameof(EsCreditoModificable))]
    public partial VentaDetalle? Venta { get; private set; }

    // Corre una sola acción a la vez, porque abonar y saldar juntas cobrarían dos veces.
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(
        nameof(RegistrarAbonoCommand), nameof(SaldarCommand), nameof(AnularAbonoCommand), nameof(GuardarComisionCommand),
        nameof(GuardarDatosCommand), nameof(AnularCommand))]
    private partial bool Ocupado { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(
        nameof(AbrirCommand), nameof(VerReciboCommand), nameof(RegistrarAbonoCommand), nameof(SaldarCommand), nameof(AnularAbonoCommand),
        nameof(GuardarComisionCommand), nameof(GuardarDatosCommand), nameof(AnularCommand))]
    private partial bool Desactualizada { get; set; }

    private bool PuedeActuar => !Ocupado && !Desactualizada;

    private bool PuedeAbrir => !Desactualizada;

    // El botón de un formulario ya cerrado conserva el foco un instante, y un segundo Intro no debe volver a usarlo.
    private bool PuedeAbonar => PuedeActuar && Formularios.Abierto == FormularioDeVenta.Abono;

    private bool PuedeCorregir => PuedeActuar && Formularios.Abierto == FormularioDeVenta.Correccion;

    private bool PuedeAnular => PuedeActuar && Formularios.Abierto == FormularioDeVenta.Anulacion;

    public bool HayVenta => Venta is not null;

    public TextosDeVenta? Textos => Venta is null ? null : new TextosDeVenta(Venta, Hoy);

    public bool PuedeCobrar => Venta is { Anulada: false, Saldo: > 0 };

    public bool PuedeModificar => Venta is { Anulada: false };

    public bool EsCreditoModificable => PuedeModificar && Venta!.Condicion == CondicionDePago.Credito;

    private DateOnly Hoy => DateOnly.FromDateTime(_reloj.GetLocalNow().Date);

    public async Task CargarAsync(Guid? ventaId)
    {
        int turno = _turnos.Pedir();
        VentaPedida = ventaId;
        if (ventaId is not Guid id)
        {
            // Al saldar con el filtro "Deben", la venta sale de la lista y este aviso es lo único que lo confirma.
            Mostrar(null);
            return;
        }

        // Volver a leer la misma no borra el aviso de lo que se acaba de hacer con ella.
        if (id != Venta?.Id)
        {
            Aviso.Ocultar();
        }

        try
        {
            await CargarOpcionesAsync(turno);
            var venta = await _consulta.ObtenerDetalleAsync(id);
            if (_turnos.EsVigente(turno))
            {
                Mostrar(venta);
            }
        }
        catch when (_turnos.EsVigente(turno))
        {
            // Sin esto, al refrescar la lista parecería que ya se pidió y no se volvería a intentar.
            VentaPedida = null;
            if (id != Venta?.Id)
            {
                Mostrar(null);
            }

            throw;
        }
    }

    [RelayCommand(CanExecute = nameof(PuedeAbrir))]
    private void Abrir(FormularioDeVenta formulario)
    {
        if (Venta is not { } venta)
        {
            return;
        }

        OcultarElError();
        Formularios.Alternar(formulario, venta);
    }

    [RelayCommand(CanExecute = nameof(PuedeAbrir), AllowConcurrentExecutions = true)]
    private Task VerReciboAsync(PagoRegistrado? pago)
    {
        if (Venta is not { } venta)
        {
            return Task.CompletedTask;
        }

        OcultarElError();
        return Formularios.AlternarReciboAsync(venta, pago?.Id);
    }

    private void OcultarElError()
    {
        if (Aviso.Severidad == InfoBarSeverity.Error)
        {
            Aviso.Ocultar();
        }
    }

    private async Task CargarOpcionesAsync(int turno)
    {
        if (_opcionesCargadas)
        {
            return;
        }

        var opciones = await _ventas.ObtenerOpcionesAsync();
        if (!_turnos.EsVigente(turno))
        {
            return;
        }

        Formularios.MostrarOpciones(opciones);
        _opcionesCargadas = true;
    }

    private void Mostrar(VentaDetalle? venta)
    {
        bool sigueCorrigiendo = venta is { Anulada: false } && venta.Id == Venta?.Id && Formularios.QuedaPorGuardar;
        Venta = venta;
        Desactualizada = false;
        Lineas.Reemplazar(venta?.Lineas.Select(l => LineaConImagen.De(l, _imagenes)) ?? []);
        Hitos.Reemplazar(venta is null ? [] : HitoDePago.De(venta, Hoy));
        if (!sigueCorrigiendo)
        {
            Formularios.Cerrar(Venta);
        }
    }

    private void AlCambiarLosFormularios(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FormulariosDeVentaViewModel.Abierto))
        {
            RegistrarAbonoCommand.NotifyCanExecuteChanged();
            SaldarCommand.NotifyCanExecuteChanged();
            GuardarComisionCommand.NotifyCanExecuteChanged();
            GuardarDatosCommand.NotifyCanExecuteChanged();
            AnularCommand.NotifyCanExecuteChanged();
        }
    }
}
