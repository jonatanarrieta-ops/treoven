using System.IO;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Tests.Common;

public sealed class InstanciaUnicaTests
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "Ledger.Pruebas", Guid.NewGuid().ToString("N"));

    [Fact]
    public void Reservar_ConLaMismaCarpetaYaAbierta_DevuelveNull()
    {
        using var primera = InstanciaUnica.Reservar(_carpeta, []);

        // En otro hilo, como lo haría otro proceso: quien ya tiene un Mutex lo puede volver a tomar.
        bool otraLaReservo = true;
        var hilo = new Thread(() =>
        {
            using var otra = InstanciaUnica.Reservar(_carpeta, []);
            otraLaReservo = otra is not null;
        });
        hilo.Start();
        hilo.Join();

        primera.ShouldNotBeNull();
        otraLaReservo.ShouldBeFalse();
    }

    [Fact]
    public void Reservar_ConOtraCarpeta_NoChoca()
    {
        using var real = InstanciaUnica.Reservar(_carpeta, []);
        using var dePrueba = InstanciaUnica.Reservar(_carpeta + "-prueba", []);

        dePrueba.ShouldNotBeNull();
    }

    [Fact]
    public void Reservar_DespuesDeCerrarLaPrimera_Funciona()
    {
        InstanciaUnica.Reservar(_carpeta, [])!.Dispose();

        using var segunda = InstanciaUnica.Reservar(_carpeta, []);

        segunda.ShouldNotBeNull();
    }

    [Fact]
    public void Nombre_del_mutex_empieza_por_Local_Ledger() =>
        InstanciaUnica.Nombre(_carpeta).ShouldStartWith(@"Local\Ledger-");

    [Fact]
    public void Nombre_NoDependeDeMayusculasNiDeLaBarraFinal() =>
        InstanciaUnica.Nombre(@"C:\Datos\Ledger\").ShouldBe(InstanciaUnica.Nombre(@"c:\datos\ledger"));
}
