using System.IO;
using Ivranoq.Infrastructure.Almacenamiento;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Ivranoq.Desktop.Tests.Arranque;

// Serilog guarda su registro en una variable estática: otra prueba que arme el programa a la vez se quedaría con el error.
[CollectionDefinition(nameof(RegistroDiarioTests), DisableParallelization = true)]
[Collection(nameof(RegistroDiarioTests))]
public sealed class RegistroDiarioTests
{
    // La segunda copia del programa arma y suelta el registro sin escribir en él.
    [Fact]
    public void SinNadaQueEscribir_NoSeCreaElArchivo()
    {
        string carpeta = Directory.CreateTempSubdirectory("ivranoq-registro-").FullName;
        try
        {
            using (var host = App.CrearConstructor(new RutasDeDatos(carpeta)).Build())
            {
                host.Services.GetRequiredService<ILogger<App>>().ShouldNotBeNull();
            }

            Directory.GetFiles(carpeta, "*.log", SearchOption.AllDirectories).ShouldBeEmpty();
        }
        finally
        {
            Directory.Delete(carpeta, recursive: true);
        }
    }

    [Fact]
    public async Task UnErrorInesperado_QuedaEnElArchivoDelDiaConSuDetalle()
    {
        string carpeta = Directory.CreateTempSubdirectory("ivranoq-registro-").FullName;
        var rutas = new RutasDeDatos(carpeta);
        try
        {
            using (var host = App.CrearConstructor(rutas).Build())
            {
                host.Services.GetRequiredService<ILogger<App>>()
                    .Log(LogLevel.Error, default, "en la interfaz", new InvalidOperationException("se cayó la lista"), (texto, _) => texto);
            }

            string archivo = Directory.GetFiles(rutas.CarpetaLogs).ShouldHaveSingleItem();
            Path.GetFileName(archivo).ShouldMatch(@"^ivranoq-\d{8}\.log$");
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
