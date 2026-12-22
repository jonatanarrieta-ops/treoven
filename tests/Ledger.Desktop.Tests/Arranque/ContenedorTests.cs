using System.IO;
using System.Windows;
using System.Windows.Controls;
using Ledger.Desktop.Compras;
using Ledger.Desktop.Inventario;
using Ledger.Desktop.Productos;
using Ledger.Desktop.Shell;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Infrastructure.Almacenamiento;
using Microsoft.Extensions.DependencyInjection;

namespace Ledger.Desktop.Tests.Arranque;

// Un servicio sin registrar no lo ve el compilador: la pantalla que lo necesita falla cuando alguien la abre.
[Collection(nameof(AplicacionDePrueba))]
public sealed class ContenedorTests(AplicacionDePrueba aplicacion)
{
    [Fact]
    public void ElMenu_AbreTodasSusPantallas() => ConElContenedor(servicios =>
    {
        var menu = servicios.GetRequiredService<MainWindowViewModel>();
        foreach (var opcion in menu.Opciones.Append(menu.Ajustes))
        {
            var pagina = servicios.GetRequiredService(opcion.Pagina).ShouldBeAssignableTo<Page>()!;
            pagina.DataContext.ShouldNotBeNull(opcion.Texto);
        }
    });

    [Theory]
    [InlineData(typeof(VentanaProducto))]
    [InlineData(typeof(VentanaKardex))]
    [InlineData(typeof(VentanaNuevaCompra))]
    [InlineData(typeof(VentanaDetalleCompra))]
    public void LasVentanasQueAbrenEsasPantallas_TambienEstan(Type tipo) => ConElContenedor(servicios =>
    {
        var ventana = servicios.GetRequiredService(tipo).ShouldBeAssignableTo<Window>()!;
        ventana.DataContext.ShouldNotBeNull();
        ventana.Close();
    });

    // Con los registros del programa, pero sobre una carpeta que se borra: nunca la de los datos de quien prueba.
    private void ConElContenedor(Action<IServiceProvider> prueba) => aplicacion.Ejecutar(() =>
    {
        string carpeta = Directory.CreateTempSubdirectory("ledger-contenedor-").FullName;
        try
        {
            using var host = App.CrearHost(new RutasDeDatos(carpeta));
            host.Services.GetRequiredService<RutasDeDatos>().CarpetaRaiz.ShouldBe(carpeta);
            prueba(host.Services);
        }
        finally
        {
            Directory.Delete(carpeta, recursive: true);
        }
    });
}
