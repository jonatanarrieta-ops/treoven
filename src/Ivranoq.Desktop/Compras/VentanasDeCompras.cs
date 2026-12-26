using Microsoft.Extensions.DependencyInjection;

namespace Ivranoq.Desktop.Compras;

public interface IVentanasDeCompras
{
    Task<int?> RegistrarAsync();
}

public sealed class VentanasDeCompras(IServiceProvider servicios) : IVentanasDeCompras
{
    public Task<int?> RegistrarAsync() => servicios.GetRequiredService<VentanaNuevaCompra>().MostrarAsync();
}
