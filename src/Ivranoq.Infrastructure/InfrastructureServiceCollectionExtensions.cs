using Ivranoq.Application.Balance;
using Ivranoq.Application.Caja;
using Ivranoq.Application.Common;
using Ivranoq.Application.Compras;
using Ivranoq.Application.Configuracion;
using Ivranoq.Application.Gastos;
using Ivranoq.Application.Inventario;
using Ivranoq.Application.Productos;
using Ivranoq.Application.Respaldos;
using Ivranoq.Application.Seguridad;
using Ivranoq.Application.Ventas;
using Ivranoq.Infrastructure.Almacenamiento;
using Ivranoq.Infrastructure.Documentos;
using Ivranoq.Infrastructure.Imagenes;
using Ivranoq.Infrastructure.Persistencia;
using Ivranoq.Infrastructure.Persistencia.Repositorios;
using Ivranoq.Infrastructure.Respaldos;
using Ivranoq.Infrastructure.Seguridad;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ivranoq.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, RutasDeDatos rutas)
    {
        services.AddSingleton(rutas);
        services.AddDbContextFactory<IvranoqDbContext>(opciones =>
            opciones.UseSqlite(ConexionSqlite.CadenaPara(rutas.ArchivoBaseDeDatos)));
        services.AddSingleton<InicializadorBaseDeDatos>();

        services.AddSingleton<IProtectorDeSecretos>(new ProtectorPbkdf2());
        services.AddSingleton<IGeneradorDeCodigos, GeneradorDeCodigos>();
        services.AddTransient<IAccesoRepository, AccesoRepository>();
        services.AddTransient<IConfiguracionNegocioRepository, ConfiguracionNegocioRepository>();
        services.AddTransient<IListasRepository, ListasRepository>();
        services.AddTransient<IAsistenteRepository, AsistenteRepository>();
        services.AddTransient<IProductoRepository, ProductoRepository>();
        services.AddTransient<IConsultaDeBodega, ConsultaDeBodega>();
        services.AddTransient<IInventarioRepository, InventarioRepository>();
        services.AddTransient<ICompraRepository, CompraRepository>();
        services.AddTransient<IVentaRepository, VentaRepository>();
        services.AddTransient<IConsultaDeVentas, ConsultaDeVentas>();
        services.AddTransient<IConsultaDeClientes, ConsultaDeClientes>();
        services.AddTransient<IClienteRepository, ClienteRepository>();
        services.AddTransient<IGastoRepository, GastoRepository>();
        services.AddTransient<ICajaRepository, CajaRepository>();
        services.AddTransient<IConsultaDeCaja, ConsultaDeCaja>();
        services.AddTransient<IConsultaDeBalance, ConsultaDeBalance>();
        services.AddTransient<IBalanceRepository, BalanceRepository>();
        services.AddTransient<IConsultaDelUltimoRegistro, ConsultaDelUltimoRegistro>();
        services.AddSingleton<IAlmacenDeImagenes, AlmacenDeImagenes>();
        services.AddSingleton<CambioDeDatos>();
        services.AddSingleton<IAlmacenDeRespaldos, AlmacenDeRespaldos>();
        services.AddSingleton<IAlmacenDeLogo, AlmacenDeLogo>();
        services.AddTransient<IDocumentoDeCaja, DocumentoDeCaja>();
        services.AddTransient<IDocumentoDeRecibo, DocumentoDeRecibo>();

        return services;
    }
}
