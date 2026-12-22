using System.Globalization;
using System.IO;
using Ledger.Application.Productos;
using Ledger.Application.Ventas;
using Ledger.Desktop.Ventas.Clientes;
using Ledger.Desktop.Ventas.Vender;
using Ledger.Infrastructure.Almacenamiento;
using Ledger.Infrastructure.Persistencia;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace Ledger.Desktop.Tests.Arranque;

// Lo que se hace en una pantalla y se nota en otra, con los servicios y la base de verdad.
public sealed class CruceDePantallasTests
{
    [Fact]
    public async Task RenombrarAlClienteDeUnaVentaAMedias_LaDeudaQuedaEnElMismoCliente()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var cancelacion = TestContext.Current.CancellationToken;
        string carpeta = Directory.CreateTempSubdirectory("ledger-cruce-").FullName;
        try
        {
            using var host = App.CrearConstructor(new RutasDeDatos(carpeta)).Build();
            await host.Services.GetRequiredService<InicializadorBaseDeDatos>().InicializarAsync(cancelacion);
            var servicioDeClientes = host.Services.GetRequiredService<IServicioDeClientes>();
            await host.Services.GetRequiredService<IServicioDeProductos>()
                .CrearAsync(new ProductoEditado(null, "Libreta", null, 10_000m, 40_000m, 5), 10, cancelacion);
            await servicioDeClientes.CrearAsync("Ana", "300", cancelacion);

            var vender = host.Services.GetRequiredService<VenderViewModel>();
            await vender.CargarAsync();
            vender.AgregarCommand.Execute(vender.Productos[0]);
            vender.Cobro.EsCredito = true;
            vender.Cobro.Cliente = "Ana";

            var clientes = host.Services.GetRequiredService<ClientesViewModel>();
            await clientes.CargarAsync();
            await clientes.ElegirCommand.ExecuteAsync(clientes.Clientes[0]);
            clientes.Editor.Nombre = "Ana Ruiz";
            await clientes.Editor.GuardarCommand.ExecuteAsync(null);

            await vender.CargarAsync();
            await vender.CobrarCommand.ExecuteAsync(null);

            var guardado = (await servicioDeClientes.BuscarAsync(new FiltroClientes(), cancelacion)).Clientes.ShouldHaveSingleItem();
            (guardado.Nombre, guardado.Contacto, guardado.Deuda?.Saldo).ShouldBe(("Ana Ruiz", "300", 40_000m));
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            Directory.Delete(carpeta, recursive: true);
        }
    }
}
