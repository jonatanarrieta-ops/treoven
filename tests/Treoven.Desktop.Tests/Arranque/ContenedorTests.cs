using System.IO;
using System.Windows;
using System.Windows.Controls;
using Treoven.Desktop.Asistente;
using Treoven.Desktop.Caja;
using Treoven.Desktop.Compras;
using Treoven.Desktop.Productos;
using Treoven.Desktop.Seguridad;
using Treoven.Desktop.Shell;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Infrastructure.Almacenamiento;
using Microsoft.Extensions.DependencyInjection;

namespace Treoven.Desktop.Tests.Arranque;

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

    // Sus ventanas no se prueban: preguntan antes de cerrarse.
    [Theory]
    [InlineData(typeof(VentanaAccesoViewModel))]
    [InlineData(typeof(AsistenteViewModel))]
    public void LoQueSeUsaAntesDeEntrar_TambienEsta(Type tipo) => ConElContenedor(servicios =>
        servicios.GetRequiredService(tipo).ShouldNotBeNull());

    // Al armarlo se revisa además que a ningún registro le falte algo para construirse, lo abra o no una prueba.
    private void ConElContenedor(Action<IServiceProvider> prueba) => aplicacion.Ejecutar(() =>
    {
        string carpeta = Directory.CreateTempSubdirectory("ivranoq-contenedor-").FullName;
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
