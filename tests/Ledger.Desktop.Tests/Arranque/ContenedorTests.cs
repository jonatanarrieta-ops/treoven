using System.IO;
using System.Windows;
using System.Windows.Controls;
using Ledger.Desktop.Asistente;
using Ledger.Desktop.Caja;
using Ledger.Desktop.Compras;
using Ledger.Desktop.Productos;
using Ledger.Desktop.Seguridad;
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
        foreach (var tipo in menu.Opciones.Append(menu.Ajustes).SelectMany(o => o.Interiores.Prepend(o.Pagina)))
        {
            var pagina = servicios.GetRequiredService(tipo).ShouldBeAssignableTo<Page>()!;
            pagina.DataContext.ShouldNotBeNull(tipo.Name);
        }
    });

    [Theory]
    [InlineData(typeof(VentanaProducto))]
    [InlineData(typeof(VentanaNuevaCompra))]
    public void LasVentanasQueAbrenEsasPantallas_TambienEstan(Type tipo) => ConElContenedor(servicios =>
    {
        var ventana = servicios.GetRequiredService(tipo).ShouldBeAssignableTo<Window>()!;
        ventana.DataContext.ShouldNotBeNull();
        ventana.Close();
    });

    [Fact]
    public void LaVentanaDeMoverPlata_TambienEsta() => ConElContenedor(servicios =>
    {
        var ventana = servicios.GetRequiredService<VentanaMoverPlata>();
        ventana.DataContext.ShouldNotBeNull();
        ventana.Close();
    });

    [Fact]
    public void LaVentanaDeCerrarLaCaja_TambienEsta() => ConElContenedor(servicios =>
    {
        var ventana = servicios.GetRequiredService<VentanaCerrarCaja>();
        ventana.DataContext.ShouldNotBeNull();
        ventana.Close();
    });

    // Sus ventanas no: preguntan antes de cerrarse.
    [Theory]
    [InlineData(typeof(VentanaAccesoViewModel))]
    [InlineData(typeof(AsistenteViewModel))]
    public void LoQueSeUsaAntesDeEntrar_TambienEsta(Type tipo) => ConElContenedor(servicios =>
        servicios.GetRequiredService(tipo).ShouldNotBeNull());

    // Con los registros del programa, pero sobre una carpeta que se borra: nunca la de los datos de quien prueba. Al
    // armarlo se revisa además que a ningún registro le falte algo para construirse, lo abra o no una prueba.
    private void ConElContenedor(Action<IServiceProvider> prueba) => aplicacion.Ejecutar(() =>
    {
        string carpeta = Directory.CreateTempSubdirectory("ledger-contenedor-").FullName;
        try
        {
            var constructor = App.CrearConstructor(new RutasDeDatos(carpeta));
            constructor.ConfigureContainer(
                new DefaultServiceProviderFactory(new ServiceProviderOptions { ValidateOnBuild = true }));
            using var host = constructor.Build();
            host.Services.GetRequiredService<RutasDeDatos>().CarpetaRaiz.ShouldBe(carpeta);
            prueba(host.Services);
        }
        finally
        {
            Directory.Delete(carpeta, recursive: true);
        }
    });
}
