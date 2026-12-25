using System.IO;
using Ledger.Infrastructure.Almacenamiento;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Ledger.Desktop.Tests.Arranque;

// Serilog guarda su registro en una variable estática: otra prueba que arme el programa a la vez se quedaría con el error.
[CollectionDefinition(nameof(RegistroDiarioTests), DisableParallelization = true)]
[Collection(nameof(RegistroDiarioTests))]
public sealed class RegistroDiarioTests
{
    [Fact]
    public async Task UnErrorInesperado_QuedaEnElArchivoDelDiaConSuDetalle()
    {
        string carpeta = Directory.CreateTempSubdirectory("ledger-registro-").FullName;
        var rutas = new RutasDeDatos(carpeta);
        try
        {
            using (var host = App.CrearConstructor(rutas).Build())
            {
                host.Services.GetRequiredService<ILogger<App>>()
                    .Log(LogLevel.Error, default, "en la interfaz", new InvalidOperationException("se cayó la lista"), (texto, _) => texto);
            }

            string archivo = Directory.GetFiles(rutas.CarpetaLogs).ShouldHaveSingleItem();
            Path.GetFileName(archivo).ShouldMatch(@"^ledger-\d{8}\.log$");
            string escrito = await File.ReadAllTextAsync(archivo, TestContext.Current.CancellationToken);
            escrito.ShouldContain("[ERR]");
            escrito.ShouldContain("System.InvalidOperationException: se cayó la lista");
        }
        finally
        {
            Directory.Delete(carpeta, recursive: true);
        }
    }
}
