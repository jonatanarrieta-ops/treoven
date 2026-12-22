using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Ventas.Lista;

// Cobrar, corregir y anular. Cada acción toma la venta que se ve al empezar y la conserva hasta el final, aunque
// mientras tanto se elija otra.
public sealed partial class DetalleVentaViewModel
{
    public const string FechaNoEntendida =
        "La fecha del abono no se entendió. Escríbala como 15/01/2027 o elíjala en el calendario.";

    // Una acción a la vez: abonar y saldar juntas cobrarían dos veces.
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(
        nameof(RegistrarAbonoCommand), nameof(SaldarCommand), nameof(AnularAbonoCommand), nameof(GuardarComisionCommand),
        nameof(GuardarDatosCommand), nameof(AnularCommand))]
    private partial bool Ocupado { get; set; }

    private bool PuedeActuar => !Ocupado;

    [RelayCommand(CanExecute = nameof(PuedeActuar))]
    private Task RegistrarAbonoAsync()
    {
        if (!FormatoMoneda.TryInterpretar(MontoAbono, out decimal monto) || monto <= 0)
        {
            Aviso.MostrarError("Escriba cuánto abonó, por ejemplo 20.000.");
            return Task.CompletedTask;
        }

        return CobrarAsync((id, metodo, fecha) => cobros.RegistrarAbonoAsync(id, monto, metodo, fecha), "Abono registrado.");
    }

    [RelayCommand(CanExecute = nameof(PuedeActuar))]
    private Task SaldarAsync() =>
        CobrarAsync((id, metodo, fecha) => cobros.SaldarAsync(id, metodo, fecha), "Venta saldada: ya no debe nada.");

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

    [RelayCommand(CanExecute = nameof(PuedeActuar))]
    private async Task GuardarComisionAsync()
    {
        if (Venta is not { } venta)
        {
            return;
        }

        var comision = Correccion.ArmarComision();
        if (!comision.EsExitoso)
        {
            Aviso.MostrarError(comision.Error!);
            return;
        }

        await AplicarAsync(
            venta,
            () => ventas.CorregirComisionAsync(venta.Id, comision.Valor),
            "Comisión corregida.",
            Correccion.AnotarComisionGuardada);
    }

    [RelayCommand(CanExecute = nameof(PuedeActuar))]
    private async Task GuardarDatosAsync()
    {
        if (Venta is not { } venta)
        {
            return;
        }

        var datos = Correccion.ArmarDatos();
        if (!datos.EsExitoso)
        {
            Aviso.MostrarError(datos.Error!);
            return;
        }

        await AplicarAsync(
            venta,
            () => ventas.EditarAsync(venta.Id, datos.Valor),
            "Datos de la venta guardados.",
            Correccion.AnotarDatosGuardados);
    }

    [RelayCommand(CanExecute = nameof(PuedeActuar))]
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

        string mensaje = $"Los productos de la venta N° {venta.Numero} volverán al inventario y la venta dejará de contar en los totales.";
        decimal abonado = venta.Pagos.Where(p => !p.Anulado).Sum(p => p.Monto);
        if (abonado > 0)
        {
            mensaje += $"\n\nEl cliente ya había pagado {FormatoMoneda.Formatear(abonado)}: recuerde devolvérselo si corresponde.";
        }

        if (!await dialogos.ConfirmarAsync("Anular venta", mensaje, "Anular venta"))
        {
            return;
        }

        await AplicarAsync(
            venta, () => ventas.AnularAsync(venta.Id, motivo), "Venta anulada. El stock volvió al inventario.");
    }

    private Task CobrarAsync(Func<Guid, Guid, DateOnly, Task<Resultado>> cobrar, string exito)
    {
        if (Venta is not { } venta)
        {
            return Task.CompletedTask;
        }

        if (_fechaNoEntendida)
        {
            _fechaNoEntendida = false;
            Aviso.MostrarError(FechaNoEntendida);
            return Task.CompletedTask;
        }

        if (MetodoAbono is not { } metodo || FechaAbono is not DateTime fecha)
        {
            Aviso.MostrarError("Elija el método de pago y la fecha del abono.");
            return Task.CompletedTask;
        }

        return AplicarAsync(venta, () => cobrar(venta.Id, metodo.Id, DateOnly.FromDateTime(fecha)), exito);
    }

    private async Task AplicarAsync(VentaDetalle venta, Func<Task<Resultado>> accion, string exito, Action? alGuardar = null)
    {
        Ocupado = true;
        try
        {
            var resultado = await accion();
            if (!resultado.EsExitoso)
            {
                Aviso.MostrarError(ConSuVenta(venta, resultado.Error!));
                return;
            }

            // Pudo crearse un cliente. Si ya se eligió otra venta, no se vuelve a esta.
            _opcionesCargadas = false;
            if (VentaPedida == venta.Id)
            {
                alGuardar?.Invoke();
                await CargarAsync(venta.Id);
            }

            string pendiente = Abierto == FormularioDeVenta.Correccion && VentaPedida == venta.Id
                ? " Lo demás que cambió sigue sin guardar."
                : string.Empty;
            Aviso.MostrarExito(ConSuVenta(venta, exito + pendiente));
        }
        finally
        {
            Ocupado = false;
        }

        Cambio?.Invoke(this, EventArgs.Empty);
    }

    // Si ya se eligió otra venta, el aviso dice de cuál habla.
    private string ConSuVenta(VentaDetalle venta, string mensaje) =>
        VentaPedida == venta.Id ? mensaje : $"Venta N° {venta.Numero}: {mensaje}";
}
