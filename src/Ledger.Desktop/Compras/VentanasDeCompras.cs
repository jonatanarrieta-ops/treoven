using Microsoft.Extensions.DependencyInjection;

namespace Ledger.Desktop.Compras;

public interface IVentanasDeCompras
{
    // El número de la compra que se guardó; nulo si se cerró sin guardar.
    Task<int?> RegistrarAsync();
}

public sealed class VentanasDeCompras(IServiceProvider servicios) : IVentanasDeCompras
{
    public Task<int?> RegistrarAsync() => servicios.GetRequiredService<VentanaNuevaCompra>().MostrarAsync();
}
