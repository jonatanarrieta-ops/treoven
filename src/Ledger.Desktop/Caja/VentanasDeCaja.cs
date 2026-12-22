using Ledger.Application.Caja;
using Microsoft.Extensions.DependencyInjection;

namespace Ledger.Desktop.Caja;

public interface IVentanasDeCaja
{
    // Esperado: lo que debe haber en el cajón. Verdadero si se registró; falso si se cerró sin registrar.
    Task<bool> MoverPlataAsync(decimal esperado);

    // Estado: de él sale la plata que entró después, si la caja es de otro día. Verdadero si la caja quedó cerrada.
    Task<bool> CerrarAsync(DiaDeCaja caja, EstadoDeCaja estado);
}

public sealed class VentanasDeCaja(IServiceProvider servicios) : IVentanasDeCaja
{
    public Task<bool> MoverPlataAsync(decimal esperado) =>
        servicios.GetRequiredService<VentanaMoverPlata>().MostrarAsync(esperado);

    public Task<bool> CerrarAsync(DiaDeCaja caja, EstadoDeCaja estado) =>
        Task.FromResult(servicios.GetRequiredService<VentanaCerrarCaja>().Mostrar(caja, estado));
}
