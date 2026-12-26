using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using Treoven.Desktop.Common;

namespace Treoven.Desktop.Tests.Common;

public sealed class InstanciaUnicaTests
{
    private const string CualquierCuenta = "S-1-1-0";

    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "Ivranoq.Pruebas", Guid.NewGuid().ToString("N"));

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
    public void ConElProgramaAbierto_ElInstaladorLoVeDesdeCualquierCuenta()
    {
        using var abierta = InstanciaUnica.Reservar(_carpeta, []);

        using var aviso = MutexAcl.OpenExisting(
            InstanciaUnica.NombreParaElInstalador, MutexRights.Synchronize | MutexRights.ReadPermissions);
        aviso.GetAccessControl().GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<MutexAccessRule>()
            .ShouldContain(r => r.IdentityReference.Value == CualquierCuenta && r.MutexRights.HasFlag(MutexRights.Synchronize));
    }

    [Fact]
    public void ElInstalador_BuscaElMismoNombre()
    {
        File.ReadAllLines(Path.Combine(Repositorio.Raiz(), "instalador", "Treoven.iss"))
            .ShouldContain($"AppMutex={InstanciaUnica.NombreParaElInstalador}");
    }

    [Fact]
    public void Nombre_del_mutex_empieza_por_Local_Ivranoq() =>
        InstanciaUnica.Nombre(_carpeta).ShouldStartWith(@"Local\Ivranoq-");

    [Fact]
    public void Nombre_NoDependeDeMayusculasNiDeLaBarraFinal() =>
        InstanciaUnica.Nombre(@"C:\Datos\Ivranoq\").ShouldBe(InstanciaUnica.Nombre(@"c:\datos\ivranoq"));
}
