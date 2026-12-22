using Microsoft.Extensions.DependencyInjection;

namespace Ledger.Desktop.Caja;

public interface IVentanasDeCaja
{
    // Esperado: lo que debe haber en el cajón. Verdadero si se registró; falso si se cerró sin registrar.
    Task<bool> MoverPlataAsync(decimal esperado);
}

public sealed class VentanasDeCaja(IServiceProvider servicios) : IVentanasDeCaja
{
    public Task<bool> MoverPlataAsync(decimal esperado) =>
        servicios.GetRequiredService<VentanaMoverPlata>().MostrarAsync(esperado);
}
