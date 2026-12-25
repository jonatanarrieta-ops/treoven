using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Ventas.Lista;

public sealed partial class DetalleVentaViewModel
{
    [RelayCommand(CanExecute = nameof(PuedeAbonar))]
    private Task RegistrarAbonoAsync() => CobrarAsync(
        Formularios.Abono.Armar,
        (venta, abono) => _cobros.RegistrarAbonoAsync(venta, abono.Monto, abono.Pago.Metodo, abono.Pago.Fecha),
        "Abono registrado.",
        (venta, abono) => abono.Monto == venta.Saldo);

    [RelayCommand(CanExecute = nameof(PuedeAbonar))]
    private Task SaldarAsync() => CobrarAsync(
        Formularios.Abono.ArmarPago,
        (venta, pago) => _cobros.SaldarAsync(venta, pago.Metodo, pago.Fecha),
        "Venta saldada: ya no debe nada.",
        (_, _) => true);

    [RelayCommand(CanExecute = nameof(PuedeActuar))]
    private async Task AnularAbonoAsync(PagoRegistrado? pago)
    {
        if (Venta is not { } venta || pago is null)
        {
            return;
        }

        string? motivo = await _dialogos.PedirTextoAsync(
            "Anular abono",
            $"El abono de {FormatoMoneda.Formatear(pago.Monto)} del {pago.Fecha:d} dejará de contar y el saldo volverá a subir. ¿Por qué se anula?",
            "Anular abono");
        if (motivo is null)
        {
            return;
        }

        await AplicarAsync(venta, () => _cobros.AnularAbonoAsync(venta.Id, pago.Id, motivo), "Abono anulado.");
    }

    [RelayCommand(CanExecute = nameof(PuedeCorregir))]
    private Task GuardarComisionAsync()
    {
        var enviada = Formularios.Correccion.ComisionEnPantalla;
        return GuardarAsync(
            Formularios.Correccion.ArmarComision,
            (venta, porcentaje) => _ventas.CorregirComisionAsync(venta, porcentaje),
            "Comisión corregida.",
            _ => Formularios.Correccion.AnotarComisionGuardada(enviada));
    }

    [RelayCommand(CanExecute = nameof(PuedeCorregir))]
    private Task GuardarDatosAsync() => GuardarAsync(
        Formularios.Correccion.ArmarDatos,
        (venta, datos) => _ventas.EditarAsync(venta, datos),
        "Datos de la venta guardados.",
        Formularios.Correccion.AnotarDatosGuardados);

    [RelayCommand(CanExecute = nameof(PuedeAnular))]
    private async Task AnularAsync()
    {
        if (Venta is not { } venta)
        {
            return;
        }

        string motivo = Formularios.MotivoAnulacion;
        if (string.IsNullOrWhiteSpace(motivo))
        {
            Aviso.MostrarError("Escriba el motivo de la anulación.");
            return;
        }

        if (!await _dialogos.ConfirmarAsync("Anular venta", TextosDeVenta.PreguntaAlAnular(venta), "Anular venta"))
        {
            return;
        }

        await AplicarAsync(venta, () => _ventas.AnularAsync(venta.Id, motivo), "Venta anulada. El stock volvió al inventario.");
    }

    private Task CobrarAsync<T>(
        Func<Resultado<T>> armar,
        Func<Guid, T, Task<Resultado<Guid>>> cobrar,
        string exito,
        Func<VentaDetalle, T, bool> salda)
    {
        Guid pagoId = Guid.Empty;
        return GuardarAsync(
            armar,
            async (venta, escrito) =>
            {
                var cobro = await cobrar(venta, escrito);
                if (cobro.EsExitoso)
                {
                    pagoId = cobro.Valor;
                }

                return cobro;
            },
            exito,
            alReleer: venta => Formularios.MostrarAbonoAsync(venta, pagoId),
            salda: salda);
    }

    private async Task GuardarAsync<T>(
        Func<Resultado<T>> armar,
        Func<Guid, T, Task<Resultado>> enviar,
        string exito,
        Action<T>? alGuardar = null,
        Func<VentaDetalle, Task>? alReleer = null,
        Func<VentaDetalle, T, bool>? salda = null)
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

        await AplicarAsync(
            venta,
            () => enviar(venta.Id, escrito.Valor),
            exito,
            () => alGuardar?.Invoke(escrito.Valor),
            alReleer,
            salda?.Invoke(venta, escrito.Valor) ?? false);
    }

    private async Task AplicarAsync(
        VentaDetalle venta,
        Func<Task<Resultado>> accion,
        string exito,
        Action? alGuardar = null,
        Func<VentaDetalle, Task>? alReleer = null,
        bool salda = false)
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

            // Se da por guardado antes de volver a leer, para que no se pueda repetir si la lectura falla o se está
            // leyendo otra venta.
            guardado = true;
            TerminarLoGuardado(venta, exito, alGuardar);
            if (VentaPedida == venta.Id)
            {
                await CargarAsync(venta.Id);

                // Mientras se leía se pudo elegir otra venta.
                if (alReleer is not null && Releida(venta) is { } leida)
                {
                    await alReleer(leida);
                }
            }
        }
        finally
        {
            Ocupado = false;
            if (guardado)
            {
                Cambio?.Invoke(this, new CambioDeVenta(QuedoSaldada(venta, salda), ConSuVenta(venta, exito)));
            }
        }
    }

    private VentaDetalle? Releida(VentaDetalle venta) => !Desactualizada && Venta?.Id == venta.Id ? Venta : null;

    // Si no se pudo volver a leer o ya se eligió otra, solo se sabe lo que se cobró.
    private bool QuedoSaldada(VentaDetalle venta, bool salda) =>
        Releida(venta) is { } leida ? leida is { Anulada: false, Saldo: 0 } : salda;

    private void TerminarLoGuardado(VentaDetalle venta, string exito, Action? alGuardar)
    {
        // Al guardar pudo crearse un cliente o cambiar su contacto.
        _opcionesCargadas = false;
        string pendiente = string.Empty;
        if (Venta?.Id == venta.Id)
        {
            Desactualizada = true;
            alGuardar?.Invoke();
            if (Formularios.QuedaPorGuardar)
            {
                pendiente = " Lo demás que cambió sigue sin guardar.";
            }
            else
            {
                Formularios.Cerrar(Venta);
            }
        }

        // Si se está leyendo otra venta, lo que quedaba a medias se descarta al mostrarla.
        Aviso.MostrarExito(ConSuVenta(venta, VentaPedida == venta.Id ? exito + pendiente : exito));
    }

    private string ConSuVenta(VentaDetalle venta, string mensaje) =>
        VentaPedida == venta.Id ? mensaje : $"Venta N° {venta.Numero}: {mensaje}";
}
