using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Treoven.Application.Balance;
using Treoven.Application.Caja;
using Treoven.Application.Common;
using Treoven.Application.Compras;
using Treoven.Application.Configuracion;
using Treoven.Application.Gastos;
using Treoven.Application.Inventario;
using Treoven.Application.Productos;
using Treoven.Application.Respaldos;
using Treoven.Application.Seguridad;
using Treoven.Application.Ventas;
using Treoven.Infrastructure.Almacenamiento;
using Treoven.Infrastructure.Documentos;
using Treoven.Infrastructure.Imagenes;
using Treoven.Infrastructure.Persistencia;
using Treoven.Infrastructure.Persistencia.Repositorios;
using Treoven.Infrastructure.Respaldos;
using Treoven.Infrastructure.Seguridad;

namespace Treoven.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, RutasDeDatos rutas)
    {
        services.AddSingleton(rutas);
        services.AddDbContextFactory<TreovenDbContext>(opciones =>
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
