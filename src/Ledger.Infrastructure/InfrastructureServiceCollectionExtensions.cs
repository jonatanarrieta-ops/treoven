using Ledger.Application.Balance;
using Ledger.Application.Caja;
using Ledger.Application.Common;
using Ledger.Application.Compras;
using Ledger.Application.Configuracion;
using Ledger.Application.Gastos;
using Ledger.Application.Inventario;
using Ledger.Application.Productos;
using Ledger.Application.Respaldos;
using Ledger.Application.Seguridad;
using Ledger.Application.Ventas;
using Ledger.Infrastructure.Almacenamiento;
using Ledger.Infrastructure.Documentos;
using Ledger.Infrastructure.Imagenes;
using Ledger.Infrastructure.Persistencia;
using Ledger.Infrastructure.Persistencia.Repositorios;
using Ledger.Infrastructure.Respaldos;
using Ledger.Infrastructure.Seguridad;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ledger.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, RutasDeDatos rutas)
    {
        services.AddSingleton(rutas);
        services.AddDbContextFactory<LedgerDbContext>(opciones =>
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
