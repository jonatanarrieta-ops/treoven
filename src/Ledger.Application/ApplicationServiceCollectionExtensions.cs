using Ledger.Application.Balance;
using Ledger.Application.Caja;
using Ledger.Application.Compras;
using Ledger.Application.Configuracion;
using Ledger.Application.Gastos;
using Ledger.Application.Inicio;
using Ledger.Application.Inventario;
using Ledger.Application.Productos;
using Ledger.Application.Respaldos;
using Ledger.Application.Seguridad;
using Ledger.Application.Ventas;
using Microsoft.Extensions.DependencyInjection;

namespace Ledger.Application;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddTransient<IServicioDeAcceso, ServicioDeAcceso>();
        services.AddTransient<IServicioDeConfiguracion, ServicioDeConfiguracion>();
        services.AddTransient<IServicioDeListas, ServicioDeListas>();
        services.AddTransient<IServicioDeAsistente, ServicioDeAsistente>();
        services.AddTransient<IServicioDeProductos, ServicioDeProductos>();
        services.AddTransient<IServicioDeInventario, ServicioDeInventario>();
        services.AddTransient<IServicioDeCompras, ServicioDeCompras>();
        services.AddTransient<IServicioDeVentas, ServicioDeVentas>();
        services.AddTransient<IServicioDeCobros, ServicioDeCobros>();
        services.AddTransient<IServicioDeConsultaDeVentas, ServicioDeConsultaDeVentas>();
        services.AddTransient<IServicioDeRecibos, ServicioDeRecibos>();
        services.AddTransient<IServicioDeClientes, ServicioDeClientes>();
        services.AddTransient<IServicioDeGastos, ServicioDeGastos>();
        services.AddTransient<IServicioDeCaja, ServicioDeCaja>();
        services.AddTransient<IServicioDeBalance, ServicioDeBalance>();
        services.AddTransient<IServicioDeInicio, ServicioDeInicio>();
        services.AddTransient<IServicioDeRespaldos, ServicioDeRespaldos>();
        return services;
    }
}
