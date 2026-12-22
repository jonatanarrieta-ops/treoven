using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Productos;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;
using Ledger.Domain.Common;
using Ledger.Domain.Ventas;

namespace Ledger.Desktop.Ventas;

public sealed record LineaConImagen(LineaVendida Linea, string? RutaMiniatura, string? RutaImagen);

// Panel derecho de "Ver ventas": la venta elegida y lo que se puede hacer con ella.
public sealed partial class DetalleVentaViewModel(
    IServicioDeConsultaDeVentas consulta,
    IServicioDeVentas ventas,
    IServicioDeCobros cobros,
    IAlmacenDeImagenes imagenes,
    IDialogos dialogos,
    TimeProvider reloj) : ObservableObject
{
    private bool _opcionesCargadas;

    // Algo cambió en la venta: la lista y los totales deben refrescarse.
    public event EventHandler? Cambio;

    public Aviso Aviso { get; } = new();

    public ObservableCollection<LineaConImagen> Lineas { get; } = [];

    public ObservableCollection<PagoRegistrado> Pagos { get; } = [];

    public ObservableCollection<OpcionDeLista> MetodosPago { get; } = [];

    public ObservableCollection<CanalResumen> Canales { get; } = [];

    public ObservableCollection<ClienteResumen> Clientes { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(HayVenta), nameof(Titulo), nameof(EsCredito), nameof(PuedeCobrar), nameof(PuedeModificar),
        nameof(EsContadoModificable), nameof(EsCreditoModificable), nameof(Bruto), nameof(TextoComision), nameof(ComisionValor), nameof(Neto),
        nameof(Abonado), nameof(Saldo), nameof(TextoSaldar))]
    public partial VentaDetalle? Venta { get; set; }

    [ObservableProperty]
    public partial string MontoAbono { get; set; } = string.Empty;

    [ObservableProperty]
    public partial OpcionDeLista? MetodoAbono { get; set; }

    [ObservableProperty]
    public partial DateTime? FechaAbono { get; set; }

    [ObservableProperty]
    public partial bool AplicarComision { get; set; }

    [ObservableProperty]
    public partial string Comision { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Cliente { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Contacto { get; set; } = string.Empty;

    [ObservableProperty]
    public partial CanalResumen? Canal { get; set; }

    [ObservableProperty]
    public partial OpcionDeLista? MetodoContado { get; set; }

    [ObservableProperty]
    public partial string MotivoAnulacion { get; set; } = string.Empty;

    public bool HayVenta => Venta is not null;

    public string Titulo => Venta is null ? string.Empty : $"Venta N° {Venta.Numero}";

    public bool EsCredito => Venta?.Condicion == CondicionDePago.Credito;

    public bool PuedeCobrar => Venta is { Anulada: false, Saldo: > 0 };

    public bool PuedeModificar => Venta is { Anulada: false };

    public bool EsContadoModificable => PuedeModificar && !EsCredito;

    public bool EsCreditoModificable => PuedeModificar && EsCredito;

    public string Bruto => FormatoMoneda.Formatear(Venta?.Bruto ?? 0m);

    public string TextoComision => Venta is { PorcentajeComision: > 0 } v
        ? $"Comisión ({v.PorcentajeComision.ToString("0.##", CultureInfo.CurrentCulture)} %)"
        : "Comisión";

    public string ComisionValor => FormatoMoneda.Formatear(Venta?.Comision ?? 0m);

    public string Neto => FormatoMoneda.Formatear(Venta?.Neto ?? 0m);

    public string Abonado => FormatoMoneda.Formatear(Venta?.Abonado ?? 0m);

    public string Saldo => FormatoMoneda.Formatear(Venta?.Saldo ?? 0m);

    public string TextoSaldar => $"Saldar {Saldo}";

    public async Task CargarAsync(Guid? ventaId)
    {
        Aviso.Ocultar();
        if (ventaId is not Guid id)
        {
            Mostrar(null);
            return;
        }

        await CargarOpcionesAsync();
        Mostrar(await consulta.ObtenerDetalleAsync(id));
    }

    [RelayCommand]
    private Task RegistrarAbonoAsync()
    {
        if (!FormatoMoneda.TryInterpretar(MontoAbono, out decimal monto) || monto <= 0)
        {
            Aviso.MostrarError("Escriba cuánto abonó, por ejemplo 20.000.");
            return Task.CompletedTask;
        }

        return CobrarAsync((id, metodo, fecha) => cobros.RegistrarAbonoAsync(id, monto, metodo, fecha), "Abono registrado.");
    }

    [RelayCommand]
    private Task SaldarAsync() =>
        CobrarAsync((id, metodo, fecha) => cobros.SaldarAsync(id, metodo, fecha), "Venta saldada: ya no debe nada.");

    [RelayCommand]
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

        await AplicarAsync(cobros.AnularAbonoAsync(venta.Id, pago.Id, motivo), "Abono anulado.");
    }

    [RelayCommand]
    private async Task GuardarComisionAsync()
    {
        if (Venta is not { } venta)
        {
            return;
        }

        decimal? porcentaje = null;
        if (AplicarComision)
        {
            if (!decimal.TryParse(Comision, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal valor))
            {
                Aviso.MostrarError("Escriba el porcentaje de la comisión, por ejemplo 10 o 7,5.");
                return;
            }

            porcentaje = valor;
        }

        await AplicarAsync(ventas.CorregirComisionAsync(venta.Id, porcentaje), "Comisión corregida.");
    }

    [RelayCommand]
    private async Task GuardarDatosAsync()
    {
        if (Venta is not { } venta)
        {
            return;
        }

        if (Canal is null)
        {
            Aviso.MostrarError("Elija el canal de venta.");
            return;
        }

        var datos = new DatosDeVentaEditados(
            Cliente, Contacto, Canal.Id, EsCredito ? null : MetodoContado?.Id, venta.FechaAcordada);
        await AplicarAsync(ventas.EditarAsync(venta.Id, datos), "Datos de la venta guardados.");
    }

    [RelayCommand]
    private async Task AnularAsync()
    {
        if (Venta is not { } venta)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(MotivoAnulacion))
        {
            Aviso.MostrarError("Escriba el motivo de la anulación.");
            return;
        }

        decimal abonado = Pagos.Where(p => !p.Anulado).Sum(p => p.Monto);
        string mensaje = $"Los productos de la venta N° {venta.Numero} volverán al inventario y la venta dejará de contar en los totales.";
        if (abonado > 0)
        {
            mensaje += $"\n\nEl cliente ya había pagado {FormatoMoneda.Formatear(abonado)}: recuerde devolvérselo si corresponde.";
        }

        if (!await dialogos.ConfirmarAsync("Anular venta", mensaje, "Anular venta"))
        {
            return;
        }

        await AplicarAsync(ventas.AnularAsync(venta.Id, MotivoAnulacion), "Venta anulada. El stock volvió al inventario.");
    }

    private Task CobrarAsync(Func<Guid, Guid, DateOnly, Task<Resultado>> cobrar, string exito)
    {
        if (Venta is not { } venta)
        {
            return Task.CompletedTask;
        }

        if (MetodoAbono is null || FechaAbono is not DateTime fecha)
        {
            Aviso.MostrarError("Elija el método de pago y la fecha del abono.");
            return Task.CompletedTask;
        }

        return AplicarAsync(cobrar(venta.Id, MetodoAbono.Id, DateOnly.FromDateTime(fecha)), exito);
    }

    private async Task AplicarAsync(Task<Resultado> accion, string exito)
    {
        var resultado = await accion;
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
            return;
        }

        Guid id = Venta!.Id;
        _opcionesCargadas = false;
        await CargarAsync(id);
        Aviso.MostrarExito(exito);
        Cambio?.Invoke(this, EventArgs.Empty);
    }

    private async Task CargarOpcionesAsync()
    {
        if (_opcionesCargadas)
        {
            return;
        }

        var opciones = await ventas.ObtenerOpcionesAsync();
        MetodosPago.Reemplazar(opciones.MetodosPago);
        Canales.Reemplazar(opciones.Canales);
        Clientes.Reemplazar(opciones.Clientes);
        _opcionesCargadas = true;
    }

    private void Mostrar(VentaDetalle? venta)
    {
        Venta = venta;
        Lineas.Clear();
        Pagos.Clear();
        if (venta is null)
        {
            return;
        }

        foreach (var linea in venta.Lineas)
        {
            Lineas.Add(new LineaConImagen(
                linea,
                linea.ImagenId is null ? null : imagenes.RutaMiniatura(linea.ImagenId),
                linea.ImagenId is null ? null : imagenes.RutaDetalle(linea.ImagenId)));
        }

        foreach (var pago in venta.Pagos)
        {
            Pagos.Add(pago);
        }

        MontoAbono = string.Empty;
        MetodoAbono = MetodosPago.FirstOrDefault();
        FechaAbono = reloj.GetLocalNow().Date;
        AplicarComision = venta.PorcentajeComision > 0;
        Comision = venta.PorcentajeComision > 0 ? venta.PorcentajeComision.ToString("0.##", CultureInfo.CurrentCulture) : string.Empty;
        Cliente = venta.Cliente ?? string.Empty;
        Contacto = venta.Contacto ?? string.Empty;
        Canal = Canales.FirstOrDefault(c => c.Id == venta.CanalId);
        Guid? metodoActual = venta.Pagos.FirstOrDefault(p => !p.Anulado)?.MetodoId;
        MetodoContado = MetodosPago.FirstOrDefault(m => m.Id == metodoActual) ?? MetodosPago.FirstOrDefault();
        MotivoAnulacion = string.Empty;
    }
}
