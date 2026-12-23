using Ledger.Application.Caja;
using Ledger.Desktop.Caja;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Inicio;

// Cuánto hay en caja o, si no se sabe, por qué.
public sealed record CajaAhora(string Cifra, string Detalle)
{
    public static readonly CajaAhora SinLeer = new("Sin datos", "No se pudo leer la caja");

    // Lo que dice un lector de pantalla.
    public string Lectura => $"En caja ahora: {Cifra}. {Detalle}";

    public static CajaAhora De(EstadoDeCaja estado) => CajaViewModel.Elegir(estado) switch
    {
        VistaDeCaja.SinCerrar => new("Sin cerrar", $"La del {FechasEnTexto.DiaEnFrase(estado.SinCerrar!.Dia, estado.Hoy)}"),
        VistaDeCaja.Abierta => new(
            FormatoMoneda.FormatearPromedio(estado.DeHoy!.Cuenta.Esperado.Valor),
            $"Abierta desde las {FechasEnTexto.Hora(estado.DeHoy.Abierta)}"),
        VistaDeCaja.Cerrada => new(
            FormatoMoneda.FormatearPromedio(estado.DeHoy!.EnElCajon!.Value),
            estado.DeHoy is { CuentaCorregida: not null, CambioSinMoverElTotal: false }
                ? "Cambió después de cerrar"
                : $"Cerrada a las {FechasEnTexto.Hora(estado.DeHoy.Cerrada!.Value)}"),
        _ => new("Sin abrir", "Abrir la caja"),
    };
}
