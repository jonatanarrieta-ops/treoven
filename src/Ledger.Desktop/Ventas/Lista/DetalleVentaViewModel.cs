using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Productos;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;
using Ledger.Domain.Common;
using Ledger.Domain.Ventas;
using Wpf.Ui.Controls;

namespace Ledger.Desktop.Ventas.Lista;

// Panel derecho de "Ventas": la venta elegida. Cada acción toma la venta que se ve al empezar y la conserva hasta el
// final, aunque mientras tanto se elija otra.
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

    // Algo cambió en la venta: la lista y los totales deben refrescarse.
    public event EventHandler? Cambio;

    // La última que se pidió ver. La que se ve es Venta: mientras se lee la pedida, son distintas.
    public Guid? VentaPedida { get; private set; }

    public Aviso Aviso { get; } = new();

    public AbonoViewModel Abono { get; } = new(reloj);

    public CorreccionDeVentaViewModel Correccion { get; } = new();

    public ObservableCollection<LineaConImagen> Lineas { get; } = [];

    public ObservableCollection<HitoDePago> Hitos { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(HayVenta), nameof(Textos), nameof(PuedeCobrar), nameof(PuedeModificar), nameof(EsCreditoModificable))]
    public partial VentaDetalle? Venta { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(
        nameof(RegistrarAbonoCommand), nameof(SaldarCommand), nameof(GuardarComisionCommand), nameof(GuardarDatosCommand),
        nameof(AnularCommand))]
    public partial FormularioDeVenta Abierto { get; private set; }

    [ObservableProperty]
    public partial string MotivoAnulacion { get; set; } = string.Empty;

    // Una acción a la vez: abonar y saldar juntas cobrarían dos veces.
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(
        nameof(RegistrarAbonoCommand), nameof(SaldarCommand), nameof(AnularAbonoCommand), nameof(GuardarComisionCommand),
        nameof(GuardarDatosCommand), nameof(AnularCommand))]
    private partial bool Ocupado { get; set; }

    // Ya se guardó algo de la venta que se ve y falta volver a leerla: sus cifras son las de antes.
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(
        nameof(AbrirCommand), nameof(RegistrarAbonoCommand), nameof(SaldarCommand), nameof(AnularAbonoCommand),
        nameof(GuardarComisionCommand), nameof(GuardarDatosCommand), nameof(AnularCommand))]
    private partial bool Desactualizada { get; set; }

    private bool PuedeActuar => !Ocupado && !Desactualizada;

    private bool PuedeAbrir => !Desactualizada;

    // El botón de un formulario ya cerrado conserva el foco un instante: un segundo Intro no debe volver a usarlo.
    private bool PuedeAbonar => PuedeActuar && Abierto == FormularioDeVenta.Abono;

    private bool PuedeCorregir => PuedeActuar && Abierto == FormularioDeVenta.Correccion;

    private bool PuedeAnular => PuedeActuar && Abierto == FormularioDeVenta.Anulacion;

    public bool HayVenta => Venta is not null;

    public TextosDeVenta? Textos => Venta is null ? null : new TextosDeVenta(Venta, Hoy);

    public bool PuedeCobrar => Venta is { Anulada: false, Saldo: > 0 };

    public bool PuedeModificar => Venta is { Anulada: false };

    public bool EsCreditoModificable => PuedeModificar && Venta!.Condicion == CondicionDePago.Credito;

    // Guardar la comisión no borra lo que se estaba cambiando en los datos, ni al revés.
    private bool QuedaPorGuardar => Abierto == FormularioDeVenta.Correccion && Correccion.TieneCambios;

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

        // Volver a leer la misma no borra el aviso de lo que se acaba de hacer con ella.
        if (id != Venta?.Id)
        {
            Aviso.Ocultar();
        }

        try
        {
            await CargarOpcionesAsync(turno);
            var venta = await consulta.ObtenerDetalleAsync(id);
            if (_turnos.EsVigente(turno))
            {
                Mostrar(venta);
            }
        }
        catch when (_turnos.EsVigente(turno))
        {
            // Sin esto, al refrescar la lista parecería que ya se pidió y no se volvería a intentar.
            VentaPedida = null;
            throw;
        }
    }

    // Cerrar un formulario, o abrir otro, descarta lo que tenía escrito.
    [RelayCommand(CanExecute = nameof(PuedeAbrir))]
    private void Abrir(FormularioDeVenta formulario)
    {
        if (Venta is not { } venta)
        {
            return;
        }

        // Un error era del formulario anterior. Lo que ya se guardó se sigue diciendo.
        if (Aviso.Severidad == InfoBarSeverity.Error)
        {
            Aviso.Ocultar();
        }

        VaciarFormularios(venta);
        Abierto = Abierto == formulario ? FormularioDeVenta.Ninguno : formulario;
    }

    [RelayCommand(CanExecute = nameof(PuedeAbonar))]
    private Task RegistrarAbonoAsync() => GuardarAsync(
        Abono.Armar,
        (venta, abono) => cobros.RegistrarAbonoAsync(venta, abono.Monto, abono.Pago.Metodo, abono.Pago.Fecha),
        "Abono registrado.");

    [RelayCommand(CanExecute = nameof(PuedeAbonar))]
    private Task SaldarAsync() => GuardarAsync(
        Abono.ArmarPago,
        (venta, pago) => cobros.SaldarAsync(venta, pago.Metodo, pago.Fecha),
        "Venta saldada: ya no debe nada.");

    [RelayCommand(CanExecute = nameof(PuedeActuar))]
    private async Task AnularAbonoAsync(PagoRegistrado? pago)
    {
        if (Venta is not { } venta || pago is null)
        {
            return;
        }

        string? motivo = await dialogos.PedirTextoAsync(
            "Anular abono",
            $"El abono de {FormatoMoneda.Formatear(pago.Monto)} del {pago.Fecha:d} dejará de contar y el saldo volverá a subir. ¿Por qué se anula?",
            "Anular abono");
        if (motivo is null)
        {
            return;
        }

        await AplicarAsync(venta, () => cobros.AnularAbonoAsync(venta.Id, pago.Id, motivo), "Abono anulado.");
    }

    [RelayCommand(CanExecute = nameof(PuedeCorregir))]
    private Task GuardarComisionAsync()
    {
        var enviada = Correccion.ComisionEnPantalla;
        return GuardarAsync(
            Correccion.ArmarComision,
            (venta, porcentaje) => ventas.CorregirComisionAsync(venta, porcentaje),
            "Comisión corregida.",
            _ => Correccion.AnotarComisionGuardada(enviada));
    }

    [RelayCommand(CanExecute = nameof(PuedeCorregir))]
    private Task GuardarDatosAsync() => GuardarAsync(
        Correccion.ArmarDatos,
        (venta, datos) => ventas.EditarAsync(venta, datos),
        "Datos de la venta guardados.",
        Correccion.AnotarDatosGuardados);

    [RelayCommand(CanExecute = nameof(PuedeAnular))]
    private async Task AnularAsync()
    {
        if (Venta is not { } venta)
        {
            return;
        }

        string motivo = MotivoAnulacion;
        if (string.IsNullOrWhiteSpace(motivo))
        {
            Aviso.MostrarError("Escriba el motivo de la anulación.");
            return;
        }

        if (!await dialogos.ConfirmarAsync("Anular venta", TextosDeVenta.PreguntaAlAnular(venta), "Anular venta"))
        {
            return;
        }

        await AplicarAsync(venta, () => ventas.AnularAsync(venta.Id, motivo), "Venta anulada. El stock volvió al inventario.");
    }

    private async Task GuardarAsync<T>(
        Func<Resultado<T>> armar, Func<Guid, T, Task<Resultado>> enviar, string exito, Action<T>? alGuardar = null)
    {
        if (Venta is not { } venta)
        {
            return;
        }

        var escrito = armar();
        if (!escrito.EsExitoso)
        {
            Aviso.MostrarError(escrito.Error!);
            return;
        }

        await AplicarAsync(venta, () => enviar(venta.Id, escrito.Valor), exito, () => alGuardar?.Invoke(escrito.Valor));
    }

    private async Task AplicarAsync(VentaDetalle venta, Func<Task<Resultado>> accion, string exito, Action? alGuardar = null)
    {
        if (!PuedeActuar)
        {
            return;
        }

        bool guardado = false;
        Aviso.Ocultar();
        Ocupado = true;
        try
        {
            var resultado = await accion();
            if (!resultado.EsExitoso)
            {
                Aviso.MostrarError(ConSuVenta(venta, resultado.Error!));
                return;
            }

            // Antes de volver a leer: si la lectura falla o se está leyendo otra venta, lo guardado no se puede repetir.
            guardado = true;
            TerminarLoGuardado(venta, exito, alGuardar);
            if (VentaPedida == venta.Id)
            {
                await CargarAsync(venta.Id);
            }
        }
        finally
        {
            Ocupado = false;
            if (guardado)
            {
                Cambio?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    private void TerminarLoGuardado(VentaDetalle venta, string exito, Action? alGuardar)
    {
        // Pudo crearse un cliente o cambiar su contacto.
        _opcionesCargadas = false;
        string pendiente = string.Empty;
        if (Venta?.Id == venta.Id)
        {
            Desactualizada = true;
            alGuardar?.Invoke();
            if (QuedaPorGuardar)
            {
                pendiente = " Lo demás que cambió sigue sin guardar.";
            }
            else
            {
                CerrarFormulario();
            }
        }

        // Si se está leyendo otra venta, lo que quedaba a medias se descarta al mostrarla.
        Aviso.MostrarExito(ConSuVenta(venta, VentaPedida == venta.Id ? exito + pendiente : exito));
    }

    // Si ya se eligió otra venta, el aviso dice de cuál habla.
    private string ConSuVenta(VentaDetalle venta, string mensaje) =>
        VentaPedida == venta.Id ? mensaje : $"Venta N° {venta.Numero}: {mensaje}";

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

        Abono.MetodosPago.Reemplazar(opciones.MetodosPago);
        Correccion.MostrarOpciones(opciones);
        _opcionesCargadas = true;
    }

    private void Mostrar(VentaDetalle? venta)
    {
        bool sigueCorrigiendo = venta is { Anulada: false } && venta.Id == Venta?.Id && QuedaPorGuardar;
        Venta = venta;
        Desactualizada = false;
        Lineas.Reemplazar(venta?.Lineas.Select(l => LineaConImagen.De(l, imagenes)) ?? []);
        Hitos.Reemplazar(venta is null ? [] : HitoDePago.De(venta, Hoy));
        if (!sigueCorrigiendo)
        {
            CerrarFormulario();
        }
    }

    private void CerrarFormulario()
    {
        Abierto = FormularioDeVenta.Ninguno;
        if (Venta is not null)
        {
            VaciarFormularios(Venta);
        }
    }

    private void VaciarFormularios(VentaDetalle venta)
    {
        Abono.Vaciar();
        MotivoAnulacion = string.Empty;
        Correccion.Empezar(venta);
    }
}
