using Microsoft.Extensions.DependencyInjection;

namespace Ledger.Desktop.Compras;

public interface IVentanasDeCompras
{
    // Ambos devuelven true si algo cambió y hay que refrescar la lista.
    Task<bool> RegistrarAsync();

    Task<bool> VerAsync(Guid compraId);
}

public sealed class VentanasDeCompras(IServiceProvider servicios) : IVentanasDeCompras
{
    public Task<bool> RegistrarAsync() => servicios.GetRequiredService<VentanaNuevaCompra>().MostrarAsync();

    public Task<bool> VerAsync(Guid compraId) => servicios.GetRequiredService<VentanaDetalleCompra>().MostrarAsync(compraId);
}
