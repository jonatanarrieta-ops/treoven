using Ivranoq.Application.Balance;
using Ivranoq.Application.Caja;
using Ivranoq.Application.Compras;
using Ivranoq.Application.Configuracion;
using Ivranoq.Application.Gastos;
using Ivranoq.Application.Inicio;
using Ivranoq.Application.Inventario;
using Ivranoq.Application.Productos;
using Ivranoq.Application.Respaldos;
using Ivranoq.Application.Seguridad;
using Ivranoq.Application.Ventas;
using Microsoft.Extensions.DependencyInjection;

namespace Ivranoq.Application;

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
