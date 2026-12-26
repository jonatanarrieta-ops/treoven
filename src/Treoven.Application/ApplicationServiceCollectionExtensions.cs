using Treoven.Application.Balance;
using Treoven.Application.Caja;
using Treoven.Application.Compras;
using Treoven.Application.Configuracion;
using Treoven.Application.Gastos;
using Treoven.Application.Inicio;
using Treoven.Application.Inventario;
using Treoven.Application.Productos;
using Treoven.Application.Respaldos;
using Treoven.Application.Seguridad;
using Treoven.Application.Ventas;
using Microsoft.Extensions.DependencyInjection;

namespace Treoven.Application;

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
