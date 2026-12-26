using Ivranoq.Application.Configuracion;
using Ivranoq.Desktop.Ajustes;
using Ivranoq.Desktop.Arranque;
using Ivranoq.Desktop.Asistente;
using Ivranoq.Desktop.Balance;
using Ivranoq.Desktop.Caja;
using Ivranoq.Desktop.Common;
using Ivranoq.Desktop.Compras;
using Ivranoq.Desktop.Gastos;
using Ivranoq.Desktop.Inicio;
using Ivranoq.Desktop.Inventario;
using Ivranoq.Desktop.Productos;
using Ivranoq.Desktop.Respaldos;
using Ivranoq.Desktop.Seguridad;
using Ivranoq.Desktop.Shell;
using Ivranoq.Desktop.Tema;
using Ivranoq.Desktop.Ventas;
using Ivranoq.Desktop.Ventas.Clientes;
using Ivranoq.Desktop.Ventas.Lista;
using Ivranoq.Desktop.Ventas.Recibos;
using Ivranoq.Desktop.Ventas.Vender;
using Microsoft.Extensions.DependencyInjection;

namespace Ivranoq.Desktop;

public static class DesktopServiceCollectionExtensions
{
    public static IServiceCollection AddDesktop(this IServiceCollection services) => services
        .AddComunes()
        .AddEntrada()
        .AddAjustes()
        .AddProductos()
        .AddCompras()
        .AddVentas()
        .AddDinero();

    private static IServiceCollection AddComunes(this IServiceCollection services)
    {
        services.AddSingleton<MainWindowViewModel>();
        services.AddSingleton<MainWindow>();
        services.AddSingleton<BloqueoDelPrograma>();
        services.AddSingleton<INavegador, Navegador>();
        services.AddSingleton<IDialogos, Dialogos>();
        services.AddSingleton<IAccionesDelSistema, AccionesDelSistema>();
        services.AddSingleton<MarcaDelNegocio>();
        services.AddSingleton<IAplicadorDeTema, AplicadorDeTema>();
        services.AddSingleton<IColorDeLaPaleta, ColorDeLaPaleta>();
        return services;
    }

    private static IServiceCollection AddEntrada(this IServiceCollection services)
    {
        services.AddTransient<VentanaAccesoViewModel>();
        services.AddTransient<VentanaAcceso>();
        services.AddTransient<AsistenteViewModel>();
        services.AddTransient<VentanaAsistente>();
        services.AddTransient<RevisionAlAbrir>();
        services.AddTransient<InicioViewModel>();
        services.AddTransient<InicioPage>();
        return services;
    }

    private static IServiceCollection AddAjustes(this IServiceCollection services)
    {
        services.AddTransient<AjustesViewModel>();
        services.AddTransient<AjustesPage>();
        services.AddTransient<NegocioViewModel>();
        services.AddTransient<LogoViewModel>();
        services.AddTransient<DatosDelReciboViewModel>();
        services.AddTransient<ColoresViewModel>();
        services.AddTransient<ListasViewModel>();
        services.AddTransient<SeguridadViewModel>();
        services.AddTransient<RespaldosViewModel>();
        services.AddSingleton<RespaldoDelDia>();
        return services;
    }

    private static IServiceCollection AddProductos(this IServiceCollection services)
    {
        // Singleton para que al volver de otra pantalla sigan los filtros y el producto elegido.
        services.AddSingleton<ProductosViewModel>();
        services.AddTransient<FichaDeProductoViewModel>();
        services.AddTransient<ProductosPage>();
        services.AddTransient<ProductoViewModel>();
        services.AddTransient<VentanaProducto>();
        services.AddSingleton<IEditorDeProductos, EditorDeProductos>();
        services.AddTransient<AjusteDeStockViewModel>();
        services.AddTransient<KardexViewModel>();
        services.AddTransient<KardexPage>();
        services.AddSingleton<ProductoPorAbrir>();
        return services;
    }

    private static IServiceCollection AddCompras(this IServiceCollection services)
    {
        services.AddTransient<ComprasViewModel>();
        services.AddTransient<ComprasPage>();
        services.AddTransient<NuevaCompraViewModel>();
        services.AddTransient<VentanaNuevaCompra>();
        services.AddTransient<DetalleCompraViewModel>();
        services.AddSingleton<IVentanasDeCompras, VentanasDeCompras>();
        return services;
    }

    private static IServiceCollection AddVentas(this IServiceCollection services)
    {
        // Singleton para guardar la venta a medias al ir a otra pantalla.
        services.AddSingleton<VenderViewModel>();
        services.AddTransient<VenderPage>();
        services.AddTransient<ReciboViewModel>();
        services.AddTransient<DetalleVentaViewModel>();
        services.AddTransient<VentasViewModel>();
        services.AddTransient<VentasPage>();
        services.AddSingleton<VentaPorAbrir>();
        services.AddTransient<EditorDeClienteViewModel>();
        services.AddTransient<ClientesViewModel>();
        services.AddTransient<ClientesPage>();
        return services;
    }

    private static IServiceCollection AddDinero(this IServiceCollection services)
    {
        services.AddTransient<FormularioDeGastoViewModel>();
        services.AddTransient<GastosViewModel>();
        services.AddTransient<GastosPage>();
        services.AddSingleton<GastoPorRegistrar>();
        services.AddTransient<CierreEnPdf>();
        services.AddTransient<CajaViewModel>();
        services.AddTransient<CajaPage>();
        services.AddTransient<DiasDeCajaViewModel>();
        services.AddTransient<DiasDeCajaPage>();
        services.AddTransient<MoverPlataViewModel>();
        services.AddTransient<VentanaMoverPlata>();
        services.AddTransient<CerrarCajaViewModel>();
        services.AddTransient<VentanaCerrarCaja>();
        services.AddTransient<AbrirAntesDeCobrarViewModel>();
        services.AddSingleton<IVentanasDeCaja, VentanasDeCaja>();
        services.AddTransient<BalanceViewModel>();
        services.AddTransient<BalancesGuardadosViewModel>();
        services.AddTransient<BalancePage>();
        return services;
    }
}
