using Ledger.Application.Caja;
using Microsoft.Extensions.DependencyInjection;

namespace Ledger.Desktop.Caja;

public interface IVentanasDeCaja
{
    // Esperado: lo que debe haber en el cajón. Verdadero si se registró; falso si se cerró sin registrar.
    Task<bool> MoverPlataAsync(decimal esperado);

    // EfectivoDeHoy: lo que entró hoy, para no contarlo en la caja de otro día. Verdadero si la caja quedó cerrada.
    Task<bool> CerrarAsync(DiaDeCaja caja, decimal efectivoDeHoy);
}

public sealed class VentanasDeCaja(IServiceProvider servicios) : IVentanasDeCaja
{
    public Task<bool> MoverPlataAsync(decimal esperado) =>
        servicios.GetRequiredService<VentanaMoverPlata>().MostrarAsync(esperado);

    public Task<bool> CerrarAsync(DiaDeCaja caja, decimal efectivoDeHoy) =>
        Task.FromResult(servicios.GetRequiredService<VentanaCerrarCaja>().Mostrar(caja, efectivoDeHoy));
}
