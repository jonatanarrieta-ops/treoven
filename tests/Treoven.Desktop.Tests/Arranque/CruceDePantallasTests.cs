using System.Globalization;
using System.IO;
using Treoven.Application.Balance;
using Treoven.Application.Caja;
using Treoven.Application.Productos;
using Treoven.Application.Ventas;
using Treoven.Desktop.Caja;
using Treoven.Desktop.Inicio;
using Treoven.Desktop.Inventario;
using Treoven.Desktop.Productos;
using Treoven.Desktop.Shell;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Desktop.Tests.Ventas.Lista;
using Treoven.Desktop.Ventas.Clientes;
using Treoven.Desktop.Ventas.Vender;
using Treoven.Infrastructure.Almacenamiento;
using Treoven.Infrastructure.Persistencia;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace Treoven.Desktop.Tests.Arranque;

public sealed class CruceDePantallasTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(-5));

    [Fact]
    public Task RenombrarAlClienteDeUnaVentaAMedias_LaDeudaQuedaEnElMismoCliente() => ConElProgramaAsync(
        async (servicios, cancelacion) =>
        {
            var servicioDeClientes = servicios.GetRequiredService<IServicioDeClientes>();
            await servicios.GetRequiredService<IServicioDeProductos>()
                .CrearAsync(new ProductoEditado(null, "Libreta", null, 10_000m, 40_000m, 5), 10, cancelacion);
            await servicioDeClientes.CrearAsync("Ana", "300", cancelacion);

            var vender = servicios.GetRequiredService<VenderViewModel>();
            await vender.CargarAsync();
            vender.AgregarCommand.Execute(vender.Productos[0]);
            vender.Cobro.EsCredito = true;
            vender.Cobro.Cliente = "Ana";

            var clientes = servicios.GetRequiredService<ClientesViewModel>();
            await clientes.CargarAsync();
            await clientes.ElegirCommand.ExecuteAsync(clientes.Clientes[0]);
            clientes.Editor.Nombre = "Ana Ruiz";
            await clientes.Editor.GuardarCommand.ExecuteAsync(null);

            await vender.CargarAsync();
            await vender.CobrarCommand.ExecuteAsync(null);

            var guardado = (await servicioDeClientes.BuscarAsync(new FiltroClientes(), cancelacion)).Clientes.ShouldHaveSingleItem();
            (guardado.Nombre, guardado.Contacto, guardado.Deuda?.Saldo).ShouldBe(("Ana Ruiz", "300", 40_000m));
        });

    [Fact]
    public Task AjustarElStockDesdePorReponer_AlVolverSigueElAvisoYLaFichaDiceElStockNuevo() => ConElProgramaAsync(
        async (servicios, cancelacion) =>
        {
            var servicioDeProductos = servicios.GetRequiredService<IServicioDeProductos>();
            await servicioDeProductos.CrearAsync(new ProductoEditado(null, "Bota", null, 10_000m, 40_000m, 5), 2, cancelacion);
            await servicioDeProductos.CrearAsync(new ProductoEditado(null, "Gorra", null, 10_000m, 40_000m, 5), 1, cancelacion);
            var bodega = servicios.GetRequiredService<ProductosViewModel>();
            await bodega.CargarAsync();
            bodega.Avisos.Single(a => a.Valor.Tipo == TipoDeAviso.PorReponer).EsElegida = true;
            bodega.FilaSeleccionada = bodega.Filas[0];

            bodega.Ficha.AjustarStockCommand.Execute(null);
            servicios.GetRequiredService<MainWindowViewModel>().PaginaActual.ShouldBe(typeof(KardexPage));
            var kardex = servicios.GetRequiredService<KardexViewModel>();
            await kardex.CargarAsync();
            kardex.VieneAAjustar.ShouldBeTrue();
            kardex.Ajuste.Cantidad = "18";
            kardex.Ajuste.Motivo = "Conteo físico";
            await kardex.Ajuste.RegistrarCommand.ExecuteAsync(null);
            (kardex.Producto!.Nombre, kardex.Producto.StockActual).ShouldBe(("Bota", 20));

            kardex.VolverCommand.Execute(null);
            servicios.GetRequiredService<MainWindowViewModel>().PaginaActual.ShouldBe(typeof(ProductosPage));
            servicios.GetRequiredService<ProductosViewModel>().ShouldBeSameAs(bodega);
            await bodega.CargarAsync();

            bodega.Filas.Select(f => f.Producto.Nombre).ShouldBe(["Gorra"]);
            (bodega.Ficha.Producto!.Producto.Nombre, bodega.Ficha.Producto.Producto.StockActual).ShouldBe(("Bota", 20));
        });

    [Fact]
    public Task AbrirLaCajaConLaPrimeraVenta_InicioYCajaDicenLoMismo()
    {
        var ventanas = new VentanasDeCajaFalsas();
        return ConElProgramaAsync(
            async (servicios, cancelacion) =>
            {
                ventanas.AlPreguntar = sePuedeVender =>
                {
                    var pregunta = servicios.GetRequiredService<AbrirAntesDeCobrarViewModel>();
                    return pregunta.PreguntarAsync(sePuedeVender, () =>
                    {
                        pregunta.Base = "100.000";
                        pregunta.AbrirYCobrarCommand.ExecuteAsync(null).IsCompletedSuccessfully.ShouldBeTrue();
                    });
                };
                await servicios.GetRequiredService<IServicioDeProductos>()
                    .CrearAsync(new ProductoEditado(null, "Libreta", null, 10_000m, 40_000m, 5), 10, cancelacion);
                var vender = servicios.GetRequiredService<VenderViewModel>();
                await vender.CargarAsync();
                vender.AgregarCommand.Execute(vender.Productos[0]);

                await vender.CobrarCommand.ExecuteAsync(null);

                var caja = servicios.GetRequiredService<CajaViewModel>();
                await caja.CargarAsync();
                var enInicio = CajaAhora.De(await servicios.GetRequiredService<IServicioDeCaja>().ObtenerAsync(cancelacion));
                (caja.Vista, caja.Esperado, enInicio.Cifra).ShouldBe((VistaDeCaja.Abierta, "$ 140.000", "$ 140.000"));
            },
            ventanas);
    }

    // Con centavos: redondear cada parte por su lado daría un peso menos que Balance.
    [Fact]
    public Task InventarioAPrecioReal_EnProductosActivosMasInactivosEsLoDeBalance() => ConElProgramaAsync(
        async (servicios, cancelacion) =>
        {
            var servicioDeProductos = servicios.GetRequiredService<IServicioDeProductos>();
            await servicioDeProductos.CrearAsync(new ProductoEditado(null, "Bota", null, 10_000.40m, 40_000m, null), 1, cancelacion);
            var retirado = new ProductoEditado(null, "Retirado", null, 5_000.40m, 40_000m, null);
            Guid id = (await servicioDeProductos.CrearAsync(retirado, 1, cancelacion)).Valor;
            (await servicioDeProductos.EditarAsync(id, retirado with { Activo = false }, cancelacion)).EsExitoso.ShouldBeTrue();

            var bodega = servicios.GetRequiredService<ProductosViewModel>();
            await bodega.CargarAsync();
            var hoy = DateOnly.FromDateTime(Ahora.DateTime);
            var balance = (await servicios.GetRequiredService<IServicioDeBalance>().CalcularAsync(hoy, hoy, cancelacion)).Datos.Indicadores;

            (balance.UnidadesEnStock, balance.InventarioACosto.Valor).ShouldBe((2, 15_001m));
            bodega.Resumen.ShouldBe(
                "Inventario a precio real $ 10.000 · 1 unidad · más 1 unidad de inactivos por $\u00a05.001");
        });

    [Fact]
    public Task VentaPorEncimaDelTope_NoSeRegistraYLaVentaEnCursoSigueIgual() => ConElProgramaAsync(
        async (servicios, cancelacion) =>
        {
            var servicioDeProductos = servicios.GetRequiredService<IServicioDeProductos>();
            await servicioDeProductos.CrearAsync(new ProductoEditado(null, "Bota", null, 10_000m, 40_000m, null), 5, cancelacion);
            var vender = servicios.GetRequiredService<VenderViewModel>();
            await vender.CargarAsync();
            vender.AgregarCommand.Execute(vender.Productos[0]);
            var linea = vender.Carrito.Lineas[0];
            (linea.TextoCantidad, linea.TextoPrecio) = ("2", "999.999.999.999");

            await vender.CobrarCommand.ExecuteAsync(null);

            vender.Aviso.Mensaje.ShouldBe("El valor de \"Bota\" es demasiado grande. Revise la cantidad y el precio de venta.");
            vender.Carrito.Lineas.ShouldHaveSingleItem().ShouldBeSameAs(linea);
            (linea.TextoCantidad, linea.TextoPrecio).ShouldBe(("2", "999.999.999.999"));
            (await servicioDeProductos.ListarActivosAsync(cancelacion)).Single().StockActual.ShouldBe(5);
        });

    private static async Task ConElProgramaAsync(
        Func<IServiceProvider, CancellationToken, Task> prueba, VentanasDeCajaFalsas? ventanas = null)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var cancelacion = TestContext.Current.CancellationToken;
        string carpeta = Directory.CreateTempSubdirectory("ivranoq-cruce-").FullName;
        try
        {
            // Sin pantalla no hay quien responda la pregunta de la caja: se cobra sin abrirla.
            var constructor = App.CrearConstructor(new RutasDeDatos(carpeta));
            constructor.Services.AddSingleton<IVentanasDeCaja>(ventanas ?? new VentanasDeCajaFalsas());
            constructor.Services.AddSingleton<TimeProvider>(new RelojFijo(Ahora));
            using var host = constructor.Build();
            await host.Services.GetRequiredService<InicializadorBaseDeDatos>().InicializarAsync(cancelacion);
            await prueba(host.Services, cancelacion);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            Directory.Delete(carpeta, recursive: true);
        }
    }
}
