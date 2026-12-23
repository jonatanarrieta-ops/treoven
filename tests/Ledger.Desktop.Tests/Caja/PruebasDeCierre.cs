using System.Globalization;
using Ledger.Desktop.Caja;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Tests.Gastos;
using static Ledger.Desktop.Tests.Caja.CajaDePrueba;

namespace Ledger.Desktop.Tests.Caja;

// Una caja abierta con $ 430.000 en el cajón, a la que se le va a contar la plata.
public abstract class PruebasDeCierre
{
    private protected readonly RelojDeGastos _reloj = new() { Ahora = new(2026, 12, 22, 19, 0, 0, TimeSpan.FromHours(-5)) };
    private protected readonly CajaFalsa _servicio = new() { Estado = Abierta() };
    private protected readonly CerrarCajaViewModel _cierre;

    private protected PruebasDeCierre()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _cierre = new CerrarCajaViewModel(_servicio, _reloj);
        _cierre.Mostrar(_servicio.Estado.DeHoy!, _servicio.Estado);
    }

    private protected Guid IdDeHoy => _servicio.Estado.DeHoy!.Id;

    private protected void Contar(params int[] cantidades)
    {
        foreach (var (casilla, cantidad) in _cierre.Billetes.Concat(_cierre.Monedas).Zip(cantidades))
        {
            casilla.Cantidad = cantidad.ToString(CultureInfo.CurrentCulture);
        }
    }

    private protected List<CampoDeCierre> Enfocados()
    {
        var enfocados = new List<CampoDeCierre>();
        _cierre.CampoPorEnfocar += (_, campo) => enfocados.Add(campo);
        return enfocados;
    }
}
