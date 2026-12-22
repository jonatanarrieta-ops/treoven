using Microsoft.Extensions.DependencyInjection;

namespace Ledger.Desktop.Compras;

public interface IVentanasDeCompras
{
    // Devuelve true si se guardó una compra y hay que refrescar la lista.
    Task<bool> RegistrarAsync();
}

public sealed class VentanasDeCompras(IServiceProvider servicios) : IVentanasDeCompras
{
    public Task<bool> RegistrarAsync() => servicios.GetRequiredService<VentanaNuevaCompra>().MostrarAsync();
}
